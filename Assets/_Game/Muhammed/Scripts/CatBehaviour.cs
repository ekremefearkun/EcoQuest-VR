using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace RecycleGame.Muhammed
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(XRSimpleInteractable))]
    [RequireComponent(typeof(BoxCollider))]
    [RequireComponent(typeof(AudioSource))]
    public sealed class CatBehaviour : MonoBehaviour
    {
        private enum CatState
        {
            Waiting,
            Wandering,
            Reacting,
            Fleeing
        }

        [Header("Wandering")]
        [SerializeField, Min(0.1f)] private float roamRadius = 7f;
        [SerializeField, Min(0.1f)] private float walkSpeed = 0.8f;
        [SerializeField] private Vector2 waitTimeRange = new(3f, 8f);

        [Header("Pet Reaction")]
        [Tooltip("Normally the Main Camera is used, so this can be left empty.")]
        [SerializeField] private Transform playerTarget;
        [SerializeField, Min(1f)] private float turnSpeed = 120f;
        [SerializeField, Min(0f)] private float turnBeforeMeowDelay = 0.45f;
        [SerializeField, Min(0.1f)] private float reactionDuration = 1.25f;
        [SerializeField, Min(0f)] private float petCooldown = 0.3f;
        [SerializeField] private Vector2Int petsBeforeFleeRange = new(4, 5);

        [Header("Fleeing")]
        [SerializeField, Min(0.1f)] private float runSpeed = 3.2f;
        [SerializeField] private Vector2 fleeDistanceRange = new(5f, 8f);
        [SerializeField, Min(0.5f)] private float maximumFleeTime = 5f;

        [Header("Animation")]
        [SerializeField] private string movementParameter = "Vert";
        [SerializeField] private string runParameter = "State";
        [SerializeField, Min(0f)] private float animationDampTime = 0.12f;

        [Header("Ground Alignment")]
        [Tooltip("The animated rig that will be kept on the physical ground. Found automatically when empty.")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private LayerMask groundLayers = ~0;
        [SerializeField] private float visualGroundOffset = -0.025f;
        [SerializeField, Min(0.1f)] private float groundProbeHeight = 0.8f;
        [SerializeField, Min(0.1f)] private float groundProbeDistance = 2f;
        [SerializeField, Min(0f)] private float groundFollowSpeed = 24f;

        [Header("Sound")]
        [Tooltip("Optional. If empty, a small procedural meow is generated at runtime.")]
        [SerializeField] private AudioClip meowClip;
        [SerializeField, Range(0f, 1f)] private float meowVolume = 0.65f;

        private const int DestinationAttempts = 16;
        private const float DestinationTolerance = 0.2f;

        private NavMeshPath pathBuffer;

        private Animator animator;
        private NavMeshAgent agent;
        private XRSimpleInteractable interactable;
        private AudioSource audioSource;

        private CatState state;
        private Vector3 homePosition;
        private Transform lastInteractor;
        private float stateTimer;
        private float nextPetTime;
        private int petCount;
        private int petsBeforeFlee;
        private bool meowedThisReaction;
        private bool fleeAfterReaction;
        private bool navigationReady;
        private RaycastHit[] groundHits;
        private float smoothedGroundY;
        private bool hasGroundHeight;
        private bool ownsMeowClip;

        private void Reset()
        {
            var navAgent = GetComponent<NavMeshAgent>();
            if (navAgent != null)
            {
                navAgent.radius = 0.16f;
                navAgent.height = 0.42f;
                navAgent.baseOffset = 0f;
                navAgent.speed = walkSpeed;
                navAgent.acceleration = 7f;
                navAgent.angularSpeed = 240f;
                navAgent.stoppingDistance = 0.12f;
                navAgent.autoBraking = true;
            }

            var hitBox = GetComponent<BoxCollider>();
            if (hitBox != null)
            {
                hitBox.center = new Vector3(0f, 0.18f, 0.04f);
                hitBox.size = new Vector3(0.26f, 0.36f, 0.6f);
            }

            var source = GetComponent<AudioSource>();
            if (source != null)
            {
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.minDistance = 0.75f;
                source.maxDistance = 12f;
            }
        }

        private void Awake()
        {
            pathBuffer = new NavMeshPath();
            groundHits = new RaycastHit[12];
            animator = GetComponent<Animator>();
            agent = GetComponent<NavMeshAgent>();
            interactable = GetComponent<XRSimpleInteractable>();
            audioSource = GetComponent<AudioSource>();

            if (visualRoot == null)
                visualRoot = FindVisualRoot();

            if (meowClip == null)
            {
                meowClip = CreateProceduralMeow();
                ownsMeowClip = true;
            }
        }

        private void OnDestroy()
        {
            // The procedural clip is not an asset; release it together with the cat.
            if (ownsMeowClip && meowClip != null)
                Destroy(meowClip);
        }

        private void OnEnable()
        {
            if (interactable != null)
                interactable.selectEntered.AddListener(OnSelected);
        }

        private void Start()
        {
            navigationReady = TryPlaceOnNavMesh();
            homePosition = transform.position;
            ResetPetThreshold();
            BeginWaiting(RandomWaitTime());

            if (!navigationReady)
            {
                Debug.LogWarning(
                    $"{name}: Cat could not find a baked NavMesh nearby. It can still react and meow, " +
                    "but wandering is disabled until a NavMesh is baked.", this);
            }
        }

        private void OnDisable()
        {
            if (interactable != null)
                interactable.selectEntered.RemoveListener(OnSelected);
        }

        private void Update()
        {
            switch (state)
            {
                case CatState.Waiting:
                    UpdateWaiting();
                    break;
                case CatState.Wandering:
                    UpdateWandering();
                    break;
                case CatState.Reacting:
                    UpdateReaction();
                    break;
                case CatState.Fleeing:
                    UpdateFleeing();
                    break;
            }

            UpdateAnimator();
        }

        private void LateUpdate()
        {
            AlignVisualToGround();
        }

        /// <summary>
        /// Can also be called from a UnityEvent if another interaction setup is preferred.
        /// </summary>
        public void Pet()
        {
            if (Time.time < nextPetTime || state == CatState.Fleeing)
                return;

            nextPetTime = Time.time + petCooldown;
            petCount++;
            fleeAfterReaction = petCount >= petsBeforeFlee;
            meowedThisReaction = false;
            stateTimer = 0f;
            state = CatState.Reacting;

            StopAgent();
        }

        private void OnSelected(SelectEnterEventArgs args)
        {
            lastInteractor = args.interactorObject?.transform;
            Pet();
        }

        private void UpdateWaiting()
        {
            stateTimer -= Time.deltaTime;
            if (stateTimer > 0f || !navigationReady)
                return;

            if (!TrySetRandomDestination())
            {
                BeginWaiting(1f);
                return;
            }

            state = CatState.Wandering;
        }

        private void UpdateWandering()
        {
            if (!IsAgentOnNavMesh())
            {
                navigationReady = false;
                BeginWaiting(RandomWaitTime());
                return;
            }

            if (HasReachedDestination())
                BeginWaiting(RandomWaitTime());
        }

        private void UpdateReaction()
        {
            stateTimer += Time.deltaTime;
            TurnTowardsPlayer();

            if (!meowedThisReaction && stateTimer >= turnBeforeMeowDelay)
            {
                PlayMeow();
                meowedThisReaction = true;
            }

            if (stateTimer < reactionDuration)
                return;

            if (fleeAfterReaction && navigationReady && TryBeginFleeing())
            {
                ResetPetThreshold();
                return;
            }

            if (fleeAfterReaction)
                ResetPetThreshold();

            BeginWaiting(RandomWaitTime());
        }

        private void UpdateFleeing()
        {
            stateTimer += Time.deltaTime;

            if (!IsAgentOnNavMesh() || HasReachedDestination() || stateTimer >= maximumFleeTime)
                BeginWaiting(RandomWaitTime());
        }

        private void BeginWaiting(float duration)
        {
            state = CatState.Waiting;
            stateTimer = Mathf.Max(0f, duration);
            fleeAfterReaction = false;
            StopAgent();
        }

        private bool TrySetRandomDestination()
        {
            if (!IsAgentOnNavMesh())
                return false;

            for (var attempt = 0; attempt < DestinationAttempts; attempt++)
            {
                var randomOffset = Random.insideUnitSphere * roamRadius;
                randomOffset.y = 0f;

                if (!TryGetReachablePoint(homePosition + randomOffset, 2f, out var destination))
                    continue;

                agent.isStopped = false;
                agent.speed = walkSpeed;
                agent.updateRotation = true;
                return agent.SetDestination(destination);
            }

            return false;
        }

        private bool TryBeginFleeing()
        {
            if (!IsAgentOnNavMesh())
                return false;

            var target = ResolvePlayerTarget();
            var away = target == null ? transform.forward : transform.position - target.position;
            away.y = 0f;

            if (away.sqrMagnitude < 0.01f)
                away = -transform.forward;

            away.Normalize();

            for (var attempt = 0; attempt < DestinationAttempts; attempt++)
            {
                var spread = Quaternion.Euler(0f, Random.Range(-40f, 40f), 0f) * away;
                var distance = Random.Range(
                    Mathf.Min(fleeDistanceRange.x, fleeDistanceRange.y),
                    Mathf.Max(fleeDistanceRange.x, fleeDistanceRange.y));

                if (!TryGetReachablePoint(transform.position + spread * distance, 2.5f, out var destination))
                    continue;

                agent.isStopped = false;
                agent.speed = runSpeed;
                agent.updateRotation = true;

                if (!agent.SetDestination(destination))
                    continue;

                state = CatState.Fleeing;
                stateTimer = 0f;
                return true;
            }

            return false;
        }

        private bool TryGetReachablePoint(Vector3 point, float sampleRadius, out Vector3 destination)
        {
            destination = default;

            if (!NavMesh.SamplePosition(point, out var hit, sampleRadius, agent.areaMask))
                return false;

            if (!NavMesh.CalculatePath(transform.position, hit.position, agent.areaMask, pathBuffer) ||
                pathBuffer.status != NavMeshPathStatus.PathComplete)
            {
                return false;
            }

            destination = hit.position;
            return true;
        }

        private bool TryPlaceOnNavMesh()
        {
            if (IsAgentOnNavMesh())
                return true;

            if (!NavMesh.SamplePosition(transform.position, out var hit, 2f, NavMesh.AllAreas))
                return false;

            return agent.Warp(hit.position);
        }

        private bool HasReachedDestination()
        {
            if (agent.pathPending)
                return false;

            return agent.remainingDistance <= agent.stoppingDistance + DestinationTolerance &&
                   (!agent.hasPath || agent.velocity.sqrMagnitude < 0.01f);
        }

        private bool IsAgentOnNavMesh()
        {
            return agent != null && agent.enabled && agent.isOnNavMesh;
        }

        private void StopAgent()
        {
            if (!IsAgentOnNavMesh())
                return;

            agent.isStopped = true;
            agent.ResetPath();
        }

        private void TurnTowardsPlayer()
        {
            var target = ResolvePlayerTarget();
            if (target == null)
                return;

            var direction = target.position - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f)
                return;

            var targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                turnSpeed * Time.deltaTime);
        }

        private Transform ResolvePlayerTarget()
        {
            if (playerTarget != null)
                return playerTarget;

            if (Camera.main != null)
                return Camera.main.transform;

            return lastInteractor;
        }

        private void UpdateAnimator()
        {
            var isMoving = state is CatState.Wandering or CatState.Fleeing;
            var movement = isMoving ? 1f : 0f;
            var running = state == CatState.Fleeing ? 1f : 0f;

            animator.SetFloat(movementParameter, movement, animationDampTime, Time.deltaTime);
            animator.SetFloat(runParameter, running, animationDampTime, Time.deltaTime);
        }

        private Transform FindVisualRoot()
        {
            var children = GetComponentsInChildren<Transform>(true);
            foreach (var child in children)
            {
                if (child != transform && child.name.EndsWith("_rig"))
                    return child;
            }

            return null;
        }

        private void AlignVisualToGround()
        {
            if (visualRoot == null || groundHits == null)
                return;

            var origin = transform.position + Vector3.up * groundProbeHeight;
            var rayDistance = groundProbeHeight + groundProbeDistance;
            var hitCount = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                groundHits,
                rayDistance,
                groundLayers,
                QueryTriggerInteraction.Ignore);

            var closestDistance = float.PositiveInfinity;
            var foundGround = false;
            var groundY = 0f;

            for (var i = 0; i < hitCount; i++)
            {
                var hit = groundHits[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform))
                    continue;

                if (hit.normal.y < 0.45f || hit.distance >= closestDistance)
                    continue;

                closestDistance = hit.distance;
                groundY = hit.point.y + visualGroundOffset;
                foundGround = true;
            }

            if (!foundGround)
                return;

            if (!hasGroundHeight || groundFollowSpeed <= 0f)
            {
                smoothedGroundY = groundY;
                hasGroundHeight = true;
            }
            else
            {
                var follow = 1f - Mathf.Exp(-groundFollowSpeed * Time.deltaTime);
                smoothedGroundY = Mathf.Lerp(smoothedGroundY, groundY, follow);
            }

            var visualPosition = visualRoot.position;
            visualPosition.y = smoothedGroundY;
            visualRoot.position = visualPosition;
        }

        private void PlayMeow()
        {
            if (meowClip == null || audioSource == null)
                return;

            audioSource.pitch = Random.Range(0.94f, 1.06f);
            audioSource.PlayOneShot(meowClip, meowVolume);
        }

        private void ResetPetThreshold()
        {
            petCount = 0;
            var minimum = Mathf.Max(1, Mathf.Min(petsBeforeFleeRange.x, petsBeforeFleeRange.y));
            var maximum = Mathf.Max(minimum, Mathf.Max(petsBeforeFleeRange.x, petsBeforeFleeRange.y));
            petsBeforeFlee = Random.Range(minimum, maximum + 1);
        }

        private float RandomWaitTime()
        {
            var minimum = Mathf.Max(0f, Mathf.Min(waitTimeRange.x, waitTimeRange.y));
            var maximum = Mathf.Max(minimum, Mathf.Max(waitTimeRange.x, waitTimeRange.y));
            return Random.Range(minimum, maximum);
        }

        private static AudioClip CreateProceduralMeow()
        {
            const int sampleRate = 22050;
            const float duration = 0.62f;
            var sampleCount = Mathf.CeilToInt(sampleRate * duration);
            var samples = new float[sampleCount];
            var phase = 0f;

            for (var i = 0; i < sampleCount; i++)
            {
                var t = i / (float)sampleRate;
                var normalized = t / duration;
                var envelope = Mathf.Sin(Mathf.PI * normalized);
                envelope *= envelope;

                var contour = Mathf.Sin(normalized * Mathf.PI);
                var vibrato = Mathf.Sin(2f * Mathf.PI * 11f * t) * 18f;
                var frequency = Mathf.Lerp(520f, 760f, contour) + vibrato;
                phase += 2f * Mathf.PI * frequency / sampleRate;

                var tone = Mathf.Sin(phase) +
                           0.32f * Mathf.Sin(phase * 2.01f) +
                           0.14f * Mathf.Sin(phase * 3.03f);

                samples[i] = tone * envelope * 0.24f;
            }

            var clip = AudioClip.Create("Procedural Cat Meow", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
