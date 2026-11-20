using System;
using System.Collections.Generic;
using Denizinyeri.Recycling;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-200)]
public sealed class CanteenTrashSpawner : MonoBehaviour
{
    [SerializeField] private RecyclingGameManager recyclingGameManager;
    [SerializeField] private EnvironmentHealthController environmentHealth;
    [SerializeField] private Transform trashContainer;
    [SerializeField] private WasteItem[] wasteItems;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private BoxCollider randomSpawnArea;
    [SerializeField, Min(0f)] private float positionJitter = 0.18f;
    [SerializeField, Min(0f)] private float minimumRandomSeparation = 1f;
    [SerializeField, Min(0f)] private float surfaceClearance = 0.08f;
    [SerializeField, Min(0f)] private float wrongReturnDelay = 0.45f;
    [SerializeField, Min(0f)] private float boundaryPadding = 4f;
    [SerializeField, Min(0f)] private float verticalDropLimit = 4f;
    [SerializeField, Min(0.05f)] private float boundaryCheckInterval = 0.25f;
    [SerializeField] private bool allowKeyboardReset = true;

    private readonly Dictionary<WasteItem, float> pendingWrongReturns = new();
    private readonly List<WasteItem> completedReturnsBuffer = new();
    private int roundIndex;
    private int observedIncorrectCount;
    private Bounds spawnBounds;
    private bool spawnBoundsReady;
    private float nextBoundaryCheckTime;

    private void Start()
    {
        ResolveReferences();
        ScatterItems();
        observedIncorrectCount = recyclingGameManager != null
            ? recyclingGameManager.IncorrectCount
            : 0;
    }

    private void Update()
    {
        if (allowKeyboardReset && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            ResetRoundAndScatter();

        UpdateWrongItemReturns();
        UpdateOutOfBoundsItems();
    }

    public void Configure(
        RecyclingGameManager manager,
        EnvironmentHealthController health,
        Transform container,
        WasteItem[] items,
        Transform[] points)
    {
        recyclingGameManager = manager;
        environmentHealth = health;
        trashContainer = container;
        wasteItems = items;
        spawnPoints = points;
        RebuildSpawnBounds();
    }

    public void ConfigureRandomSpawnArea(BoxCollider spawnArea)
    {
        randomSpawnArea = spawnArea;
        RebuildSpawnBounds();
    }

    public void ResetRoundAndScatter()
    {
        ScatterItems();
        recyclingGameManager?.BeginRound();
        pendingWrongReturns.Clear();
        observedIncorrectCount = 0;
        if (environmentHealth != null)
        {
            environmentHealth.ResetHealth();
            environmentHealth.SetUnsortedTrashCount(wasteItems != null ? wasteItems.Length : 0);
        }
    }

    public void ScatterItems()
    {
        ResolveReferences();
        if (wasteItems == null || wasteItems.Length == 0 || spawnPoints == null || spawnPoints.Length == 0)
            return;

        RebuildSpawnBounds();

        int[] pointIndices = new int[spawnPoints.Length];
        for (int i = 0; i < pointIndices.Length; i++)
            pointIndices[i] = i;

        System.Random random = new(unchecked(Environment.TickCount + roundIndex * 7919));
        List<Vector3> usedAreaPositions = new();
        roundIndex++;
        for (int i = pointIndices.Length - 1; i > 0; i--)
        {
            int swapIndex = random.Next(i + 1);
            (pointIndices[i], pointIndices[swapIndex]) = (pointIndices[swapIndex], pointIndices[i]);
        }

        for (int i = 0; i < wasteItems.Length; i++)
        {
            WasteItem item = wasteItems[i];
            Transform spawnPoint = spawnPoints[pointIndices[i % pointIndices.Length]];
            if (item == null || spawnPoint == null)
                continue;

            item.ReturnToSpawn();
            item.gameObject.SetActive(true);
            if (trashContainer != null)
                item.transform.SetParent(trashContainer, true);

            float jitterX = randomSpawnArea == null
                ? ((float)random.NextDouble() * 2f - 1f) * positionJitter
                : 0f;
            float jitterZ = randomSpawnArea == null
                ? ((float)random.NextDouble() * 2f - 1f) * positionJitter
                : 0f;
            float yaw = (float)random.NextDouble() * 360f;
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            item.transform.rotation = rotation;
            Physics.SyncTransforms();
            Collider itemCollider = item.GetComponentInChildren<Collider>();
            float verticalClearance = itemCollider != null
                ? itemCollider.bounds.extents.y + surfaceClearance
                : surfaceClearance;
            Vector3 horizontalPosition = randomSpawnArea != null
                ? GetRandomAreaPosition(random, usedAreaPositions)
                : spawnPoint.position + new Vector3(jitterX, 0f, jitterZ);
            float surfaceY = FindSurfaceY(horizontalPosition);
            Vector3 targetPosition = new(horizontalPosition.x, surfaceY + verticalClearance, horizontalPosition.z);
            item.transform.SetPositionAndRotation(targetPosition, rotation);
            item.CaptureSpawnPose();
            Rigidbody body = item.GetComponent<Rigidbody>();
            if (body != null)
            {
                body.useGravity = true;
                body.isKinematic = false;
                body.detectCollisions = true;
                body.position = targetPosition;
                body.rotation = rotation;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.WakeUp();
            }
        }
    }

    private static float FindSurfaceY(Vector3 spawnPosition)
    {
        RaycastHit[] hits = Physics.RaycastAll(
            spawnPosition + Vector3.up,
            Vector3.down,
            2.5f,
            ~0,
            QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.GetComponentInParent<WasteItem>() == null)
                return hit.point.y;
        }

        return spawnPosition.y;
    }

    private Vector3 GetRandomAreaPosition(System.Random random, List<Vector3> usedPositions)
    {
        Bounds bounds = randomSpawnArea.bounds;
        Vector3 candidate = bounds.center;
        for (int attempt = 0; attempt < 64; attempt++)
        {
            candidate = new Vector3(
                Mathf.Lerp(bounds.min.x, bounds.max.x, (float)random.NextDouble()),
                bounds.center.y,
                Mathf.Lerp(bounds.min.z, bounds.max.z, (float)random.NextDouble()));

            bool separated = true;
            foreach (Vector3 usedPosition in usedPositions)
            {
                if (Vector2.Distance(
                        new Vector2(candidate.x, candidate.z),
                        new Vector2(usedPosition.x, usedPosition.z)) < minimumRandomSeparation)
                {
                    separated = false;
                    break;
                }
            }

            if (separated)
                break;
        }

        usedPositions.Add(candidate);
        return candidate;
    }

    private void ResolveReferences()
    {
        if (recyclingGameManager == null)
            recyclingGameManager = FindFirstObjectByType<RecyclingGameManager>();
        if (environmentHealth == null)
            environmentHealth = FindFirstObjectByType<EnvironmentHealthController>();
        if (wasteItems == null || wasteItems.Length == 0)
            wasteItems = FindObjectsByType<WasteItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }

    private void UpdateWrongItemReturns()
    {
        if (recyclingGameManager == null || wasteItems == null)
            return;

        int incorrectCount = recyclingGameManager.IncorrectCount;
        if (incorrectCount < observedIncorrectCount)
        {
            pendingWrongReturns.Clear();
            observedIncorrectCount = incorrectCount;
        }

        if (incorrectCount > observedIncorrectCount)
        {
            foreach (WasteItem item in wasteItems)
            {
                if (item != null && !item.IsResolved && !item.CanBeSorted)
                    pendingWrongReturns[item] = Time.time + wrongReturnDelay;
            }

            observedIncorrectCount = incorrectCount;
        }

        if (pendingWrongReturns.Count == 0)
            return;

        List<WasteItem> completedReturns = completedReturnsBuffer;
        completedReturns.Clear();
        foreach (KeyValuePair<WasteItem, float> pendingReturn in pendingWrongReturns)
        {
            WasteItem item = pendingReturn.Key;
            if (item == null || item.IsResolved)
            {
                completedReturns.Add(item);
                continue;
            }

            if (Time.time < pendingReturn.Value)
                continue;

            item.ReturnToSpawn();
            completedReturns.Add(item);
        }

        foreach (WasteItem item in completedReturns)
            pendingWrongReturns.Remove(item);
    }

    private void UpdateOutOfBoundsItems()
    {
        if (!spawnBoundsReady || wasteItems == null || Time.unscaledTime < nextBoundaryCheckTime)
            return;

        nextBoundaryCheckTime = Time.unscaledTime + boundaryCheckInterval;
        foreach (WasteItem item in wasteItems)
        {
            if (item == null || item.IsResolved || !item.gameObject.activeInHierarchy)
                continue;

            Vector3 position = item.transform.position;
            bool outsideHorizontal =
                position.x < spawnBounds.min.x - boundaryPadding ||
                position.x > spawnBounds.max.x + boundaryPadding ||
                position.z < spawnBounds.min.z - boundaryPadding ||
                position.z > spawnBounds.max.z + boundaryPadding;
            bool outsideVertical =
                position.y < spawnBounds.min.y - verticalDropLimit ||
                position.y > spawnBounds.max.y + boundaryPadding * 2f;

            if (outsideHorizontal || outsideVertical)
                item.ReturnToSpawn();
        }
    }

    private void RebuildSpawnBounds()
    {
        if (randomSpawnArea != null)
        {
            spawnBounds = randomSpawnArea.bounds;
            spawnBoundsReady = true;
            return;
        }

        spawnBoundsReady = spawnPoints != null && spawnPoints.Length > 0;
        if (!spawnBoundsReady)
            return;

        spawnBounds = new Bounds(spawnPoints[0].position, Vector3.zero);
        for (int i = 1; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] != null)
                spawnBounds.Encapsulate(spawnPoints[i].position);
        }
    }
}
