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
        [SerializeField, Min(0.05f)] private float acceptAnimationDuration = 0.3f;
        [SerializeField, Min(0.05f)] private float rejectLockDuration = 0.65f;
        [SerializeField, Min(0.1f)] private float rejectSpeed = 2.4f;
        [SerializeField, Min(0f)] private float rejectLift = 1.15f;

        private Rigidbody body;
        private XRGrabInteractable grabInteractable;
        private Collider[] itemColliders;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private Vector3 spawnScale;
        private Coroutine activeRoutine;
        private bool spawnPoseCaptured;
        private bool sortAttemptLocked;

        public WasteCategory Category => category;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? category.ToTurkishName() + " atığı" : displayName;
        public bool IsResolved { get; private set; }

        /// <summary>
        /// Practice (tutorial) items are judged by the bins but never reach the round's
        /// score, counters or completion check.
        /// </summary>
        public bool IsPractice { get; private set; }

        public void MarkAsPractice() => IsPractice = true;
        public bool CanBeSorted => !IsResolved && !sortAttemptLocked && isActiveAndEnabled;

        private void Awake()
        {
            EnsureGrabColliderCoversVisual();
            CacheComponents();
            CaptureSpawnPose();
        }

        /// <summary>
        /// XR ray/near casters only hit colliders, never renderers. If the authored
        /// BoxCollider is drastically smaller than the visible mesh on every axis
        /// (e.g. it was sized without the parent scale), the ray slides past the
        /// visible object and the item becomes ungrabbable. Repair only that case;
        /// any collider that covers at least half of the mesh on some axis is left
        /// exactly as authored.
        /// </summary>
        private void EnsureGrabColliderCoversVisual()
        {
            if (!TryGetComponent(out BoxCollider box) ||
                !TryGetComponent(out MeshFilter meshFilter) ||
                meshFilter.sharedMesh == null)
            {
                return;
            }

            Bounds meshBounds = meshFilter.sharedMesh.bounds;
            Vector3 meshSize = meshBounds.size;
            Vector3 boxSize = box.size;
            const float minimumCoverage = 0.5f;
            if (boxSize.x >= meshSize.x * minimumCoverage ||
                boxSize.y >= meshSize.y * minimumCoverage ||
                boxSize.z >= meshSize.z * minimumCoverage)
            {
                return;
            }

            box.center = meshBounds.center;
            box.size = meshSize;
            Debug.LogWarning(
                $"{name}: BoxCollider was much smaller than its mesh ({boxSize} vs {meshSize}); " +
                "it was resized so XR rays can select it. Fix the collider in the scene/prefab.", this);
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
            sortAttemptLocked = true;
            StopActiveRoutine();
            ForceRelease();
            SetPhysicsActive(false);
            activeRoutine = StartCoroutine(AnimateAccepted(destination));
        }

        public bool TryBeginSortAttempt()
        {
            if (!CanBeSorted)
                return false;

            sortAttemptLocked = true;
            return true;
        }

        public void Reject(Vector3 outwardDirection)
        {
            if (IsResolved)
                return;

            StopActiveRoutine();
            sortAttemptLocked = true;
            ForceRelease();
            SetPhysicsActive(true);

            Vector3 planarDirection = Vector3.ProjectOnPlane(outwardDirection, Vector3.up);
            if (planarDirection.sqrMagnitude < 0.001f)
                planarDirection = Vector3.back;

            body.linearVelocity = planarDirection.normalized * rejectSpeed + Vector3.up * rejectLift;
            body.angularVelocity = Vector3.Cross(Vector3.up, planarDirection.normalized) * 3.5f;
            body.WakeUp();
            activeRoutine = StartCoroutine(UnlockAfterReject());
        }

        public void ReturnToSpawn()
        {
            StopActiveRoutine();
            if (!spawnPoseCaptured)
                CaptureSpawnPose();

            IsResolved = false;
            sortAttemptLocked = false;
            gameObject.SetActive(true);
            ForceRelease();
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            transform.localScale = spawnScale;
            SetPhysicsActive(true);
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.Sleep();
        }

        private IEnumerator UnlockAfterReject()
        {
            yield return new WaitForSeconds(rejectLockDuration);
            activeRoutine = null;
            SetPhysicsActive(true);
            if (grabInteractable != null)
                grabInteractable.enabled = true;
            sortAttemptLocked = false;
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
