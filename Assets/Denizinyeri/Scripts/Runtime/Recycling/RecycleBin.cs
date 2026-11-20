using System.Collections;
using UnityEngine;

namespace Denizinyeri.Recycling
{
    /// <summary>
    /// Geri donusum kutusu. Gorsel model ayri bir cocuk objede (varsayilan adi
    /// "Gorsel") durur, boylece model degistirilebilir; <see cref="FitToVisual"/>
    /// agiz trigger'ini, ic duvar collider'larini ve kabul noktasini yeni modelin
    /// olculerine gore yeniden kurar.
    ///
    /// Beklenen hiyerarsi:
    ///   Kutu_&lt;Kategori&gt;   [BoxCollider (trigger) + RecycleBin]
    ///     ├── Gorsel         (degistirilebilir model)
    ///     ├── Fizik          (ic duvarlar — FitToVisual uretir)
    ///     └── KabulNoktasi   (kabul edilen atigin sonlandigi yer)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class RecycleBin : MonoBehaviour
    {
        public const string VisualChildName = "Gorsel";
        public const string PhysicsChildName = "Fizik";
        public const string DestinationChildName = "KabulNoktasi";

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

        /// <summary>Gorsel modelin durdugu cocuk obje; yoksa kutunun kendisi.</summary>
        public Transform Visual
        {
            get
            {
                Transform visual = transform.Find(VisualChildName);
                return visual != null ? visual : transform;
            }
        }

        private void Reset()
        {
            Collider trigger = GetComponent<Collider>();
            trigger.isTrigger = true;
        }

        private void Awake()
        {
            propertyBlock = new MaterialPropertyBlock();
        }

        public void SetCategory(WasteCategory category)
        {
            acceptedCategory = category;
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

        /// <summary>
        /// Gorsel modelin sinirlarina bakarak agiz trigger'ini, atigin disari
        /// zipla­masini engelleyen ic duvarlari ve kabul noktasini yeniden kurar.
        /// Model degistirildikten sonra cagrilir (Inspector'daki dugme veya
        /// Tools > Denizinyeri > Kutu menusu bunu cagirir).
        /// </summary>
        public void FitToVisual()
        {
            Transform visual = Visual;
            Bounds bounds = CalculateRendererBounds(visual.gameObject);

            // Modelin kendi collider'lari kapatilir: kapak/ agiz mesh'i atigi
            // disari sektiriyor. Yerine acik kutu duvarlari konur.
            foreach (Collider modelCollider in visual.GetComponentsInChildren<Collider>(true))
            {
                if (modelCollider.gameObject != gameObject)
                    modelCollider.enabled = false;
            }

            BuildInnerWalls(bounds);
            FitTrigger(bounds);
            PlaceDestination(bounds);

            feedbackRenderers = visual.GetComponentsInChildren<Renderer>(true);
        }

        private void FitTrigger(Bounds bounds)
        {
            if (GetComponent<Collider>() is not BoxCollider trigger)
                return;

            trigger.isTrigger = true;
            trigger.center = transform.InverseTransformPoint(
                new Vector3(bounds.center.x, bounds.center.y + bounds.extents.y * 0.22f, bounds.center.z));
            trigger.size = new Vector3(
                Mathf.Max(0.25f, bounds.size.x * 0.68f),
                Mathf.Max(0.30f, bounds.size.y * 0.72f),
                Mathf.Max(0.25f, bounds.size.z * 0.68f));
        }

        private void BuildInnerWalls(Bounds bounds)
        {
            Transform existing = transform.Find(PhysicsChildName);
            if (existing != null)
                DestroyChild(existing.gameObject);

            var physicsRoot = new GameObject(PhysicsChildName);
            physicsRoot.transform.SetParent(transform, false);

            float thickness = Mathf.Clamp(Mathf.Min(bounds.size.x, bounds.size.z) * 0.10f, 0.035f, 0.07f);
            float height = Mathf.Max(0.35f, bounds.size.y * 0.92f);
            float centerY = bounds.min.y + height * 0.5f;

            AddWall(physicsRoot.transform, "Taban",
                new Vector3(bounds.center.x, bounds.min.y + thickness * 0.5f, bounds.center.z),
                new Vector3(bounds.size.x, thickness, bounds.size.z));
            AddWall(physicsRoot.transform, "Sol",
                new Vector3(bounds.min.x + thickness * 0.5f, centerY, bounds.center.z),
                new Vector3(thickness, height, bounds.size.z));
            AddWall(physicsRoot.transform, "Sag",
                new Vector3(bounds.max.x - thickness * 0.5f, centerY, bounds.center.z),
                new Vector3(thickness, height, bounds.size.z));
            AddWall(physicsRoot.transform, "On",
                new Vector3(bounds.center.x, centerY, bounds.min.z + thickness * 0.5f),
                new Vector3(bounds.size.x, height, thickness));
            AddWall(physicsRoot.transform, "Arka",
                new Vector3(bounds.center.x, centerY, bounds.max.z - thickness * 0.5f),
                new Vector3(bounds.size.x, height, thickness));
        }

        private static void AddWall(Transform parent, string name, Vector3 worldPosition, Vector3 worldSize)
        {
            var wall = new GameObject(name);
            wall.transform.SetParent(parent, true);
            wall.transform.position = worldPosition;
            wall.AddComponent<BoxCollider>().size = worldSize;
        }

        private void PlaceDestination(Bounds bounds)
        {
            Transform destination = transform.Find(DestinationChildName);
            if (destination == null)
            {
                destination = new GameObject(DestinationChildName).transform;
                destination.SetParent(transform, true);
            }

            destination.position = bounds.center - Vector3.up * bounds.extents.y * 0.15f;
            acceptDestination = destination;
        }

        private static Bounds CalculateRendererBounds(GameObject target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return new Bounds(target.transform.position + Vector3.up * 0.3f, new Vector3(0.5f, 0.6f, 0.5f));

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            return bounds;
        }

        private static void DestroyChild(GameObject target)
        {
            if (Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }

        private void OnTriggerEnter(Collider other)
        {
            WasteItem item = other.attachedRigidbody != null
                ? other.attachedRigidbody.GetComponent<WasteItem>()
                : other.GetComponentInParent<WasteItem>();

            if (item == null || !item.CanBeSorted)
                return;

            if (item.IsPractice)
            {
                SortPractice(item);
                return;
            }

            if (gameManager == null)
                gameManager = FindFirstObjectByType<RecyclingGameManager>();

            gameManager?.TrySort(item, this);
        }

        /// <summary>Raised when a practice (tutorial) item enters a bin: item, bin, correct.</summary>
        public static event System.Action<WasteItem, RecycleBin, bool> PracticeSorted;

        /// <summary>
        /// Same physical feedback as a real sort (accept animation / reject push / bin flash)
        /// but without touching the round score.
        /// </summary>
        private void SortPractice(WasteItem item)
        {
            if (!item.TryBeginSortAttempt())
                return;

            bool correct = item.Category == acceptedCategory;
            if (correct)
                item.Accept(AcceptDestination);
            else
                item.Reject(GetRejectDirection(item.transform.position));

            ShowFeedback(correct);
            PracticeSorted?.Invoke(item, this, correct);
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
