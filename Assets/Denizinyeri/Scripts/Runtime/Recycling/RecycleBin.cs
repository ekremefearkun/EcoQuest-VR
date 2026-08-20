using System.Collections;
using UnityEngine;

namespace Denizinyeri.Recycling
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class RecycleBin : MonoBehaviour
    {
        [SerializeField] private WasteCategory acceptedCategory;
        [SerializeField] private RecyclingGameManager gameManager;
        [SerializeField] private Transform acceptDestination;
        [SerializeField] private Renderer[] feedbackRenderers;
        [SerializeField, Min(0.05f)] private float feedbackDuration = 0.35f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock propertyBlock;
        private Coroutine feedbackRoutine;

        public WasteCategory AcceptedCategory => acceptedCategory;
        public Transform AcceptDestination => acceptDestination != null ? acceptDestination : transform;

        private void Reset()
        {
            Collider trigger = GetComponent<Collider>();
            trigger.isTrigger = true;
        }

        private void Awake()
        {
            propertyBlock = new MaterialPropertyBlock();
        }

        public void Configure(
            WasteCategory category,
            RecyclingGameManager manager,
            Transform destination,
            Renderer[] renderers)
        {
            acceptedCategory = category;
            gameManager = manager;
            acceptDestination = destination;
            feedbackRenderers = renderers;
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            WasteItem item = other.attachedRigidbody != null
                ? other.attachedRigidbody.GetComponent<WasteItem>()
                : other.GetComponentInParent<WasteItem>();

            if (item == null || !item.CanBeSorted)
                return;

            if (gameManager == null)
                gameManager = FindFirstObjectByType<RecyclingGameManager>();

            gameManager?.TrySort(item, this);
        }

        public Vector3 GetRejectDirection(Vector3 itemPosition)
        {
            Vector3 backward = Vector3.ProjectOnPlane(-transform.forward, Vector3.up).normalized;
            Vector3 lateralOffset = Vector3.Project(itemPosition - transform.position, transform.right);
            Vector3 lateralNudge = lateralOffset.sqrMagnitude > 0.01f ? lateralOffset.normalized * 0.15f : Vector3.zero;

            return (backward + lateralNudge).normalized;
        }

        public void ShowFeedback(bool correct)
        {
            if (feedbackRoutine != null)
                StopCoroutine(feedbackRoutine);

            feedbackRoutine = StartCoroutine(Flash(correct ? acceptedCategory.ToDisplayColor() : new Color(1f, 0.05f, 0.05f)));
        }

        private IEnumerator Flash(Color color)
        {
            ApplyColor(color, color * 1.8f);
            yield return new WaitForSeconds(feedbackDuration);
            ClearColorOverride();
            feedbackRoutine = null;
        }

        private void ApplyColor(Color baseColor, Color emissionColor)
        {
            if (feedbackRenderers == null)
                return;

            propertyBlock ??= new MaterialPropertyBlock();

            foreach (Renderer targetRenderer in feedbackRenderers)
            {
                if (targetRenderer == null)
                    continue;

                targetRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BaseColorId, baseColor);
                propertyBlock.SetColor(EmissionColorId, emissionColor);
                targetRenderer.SetPropertyBlock(propertyBlock);
            }
        }

        private void ClearColorOverride()
        {
            if (feedbackRenderers == null)
                return;

            propertyBlock ??= new MaterialPropertyBlock();

            foreach (Renderer targetRenderer in feedbackRenderers)
            {
                if (targetRenderer == null)
                    continue;

                propertyBlock.Clear();
                targetRenderer.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
