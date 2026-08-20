using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Denizinyeri.Recycling
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class WasteItem : MonoBehaviour
    {
        [SerializeField] private WasteCategory category;
        [SerializeField] private string displayName = "Atık";
        [SerializeField, Min(0.05f)] private float returnDelay = 0.75f;
        [SerializeField, Min(0.05f)] private float acceptAnimationDuration = 0.3f;

        private Rigidbody body;
        private XRGrabInteractable grabInteractable;
        private Collider[] itemColliders;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private Vector3 spawnScale;
        private Coroutine activeRoutine;
        private bool spawnPoseCaptured;

        public WasteCategory Category => category;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? category.ToTurkishName() + " atığı" : displayName;
        public bool IsResolved { get; private set; }

        private void Awake()
        {
            CacheComponents();
            CaptureSpawnPose();
        }

        private void CacheComponents()
        {
            body = GetComponent<Rigidbody>();
            grabInteractable = GetComponent<XRGrabInteractable>();
            itemColliders = GetComponentsInChildren<Collider>(true);
        }

        public void Configure(WasteCategory wasteCategory, string itemDisplayName)
        {
            category = wasteCategory;
            displayName = itemDisplayName;
        }

        public void CaptureSpawnPose()
        {
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            spawnScale = transform.localScale;
            spawnPoseCaptured = true;
        }

        public void Accept(Transform destination)
        {
            if (IsResolved)
                return;

            IsResolved = true;
            StopActiveRoutine();
            ForceRelease();
            SetPhysicsActive(false);
            activeRoutine = StartCoroutine(AnimateAccepted(destination));
        }

        public void Reject()
        {
            if (IsResolved || activeRoutine != null)
                return;

            activeRoutine = StartCoroutine(ReturnAfterDelay());
        }

        public void ReturnToSpawn()
        {
            StopActiveRoutine();
            if (!spawnPoseCaptured)
                CaptureSpawnPose();

            IsResolved = false;
            gameObject.SetActive(true);
            ForceRelease();
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            transform.localScale = spawnScale;
            SetPhysicsActive(true);
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.Sleep();
        }

        private IEnumerator ReturnAfterDelay()
        {
            yield return new WaitForSeconds(returnDelay);
            activeRoutine = null;
            ReturnToSpawn();
        }

        private IEnumerator AnimateAccepted(Transform destination)
        {
            Vector3 initialPosition = transform.position;
            Quaternion initialRotation = transform.rotation;
            Vector3 initialScale = transform.localScale;
            Vector3 targetPosition = destination != null ? destination.position : initialPosition + Vector3.down * 0.35f;

            float elapsed = 0f;
            while (elapsed < acceptAnimationDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / acceptAnimationDuration));
                transform.position = Vector3.Lerp(initialPosition, targetPosition, progress);
                transform.rotation = Quaternion.Slerp(initialRotation, Quaternion.Euler(0f, 180f, 0f) * initialRotation, progress);
                transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, progress);
                yield return null;
            }

            activeRoutine = null;
            gameObject.SetActive(false);
        }

        private void ForceRelease()
        {
            if (grabInteractable == null || !grabInteractable.isSelected)
                return;

            grabInteractable.interactionManager?.CancelInteractableSelection((IXRSelectInteractable)grabInteractable);
        }

        private void SetPhysicsActive(bool active)
        {
            if (body == null)
                CacheComponents();

            body.isKinematic = !active;
            body.detectCollisions = active;
            foreach (Collider itemCollider in itemColliders)
            {
                if (itemCollider != null)
                    itemCollider.enabled = active;
            }
        }

        private void StopActiveRoutine()
        {
            if (activeRoutine == null)
                return;

            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }
    }
}
