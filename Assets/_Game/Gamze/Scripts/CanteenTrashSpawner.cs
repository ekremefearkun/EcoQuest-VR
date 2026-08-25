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
    [SerializeField, Min(0f)] private float positionJitter = 0.18f;
    [SerializeField, Min(0f)] private float surfaceClearance = 0.08f;
    [SerializeField, Min(0f)] private float wrongReturnDelay = 0.45f;
    [SerializeField] private bool allowKeyboardReset = true;

    private readonly Dictionary<WasteItem, float> pendingWrongReturns = new();
    private int roundIndex;
    private int observedIncorrectCount;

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

        int[] pointIndices = new int[spawnPoints.Length];
        for (int i = 0; i < pointIndices.Length; i++)
            pointIndices[i] = i;

        System.Random random = new(unchecked(Environment.TickCount + roundIndex * 7919));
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

            float jitterX = ((float)random.NextDouble() * 2f - 1f) * positionJitter;
            float jitterZ = ((float)random.NextDouble() * 2f - 1f) * positionJitter;
            float yaw = (float)random.NextDouble() * 360f;
            Collider itemCollider = item.GetComponentInChildren<Collider>();
            float verticalClearance = itemCollider != null
                ? itemCollider.bounds.extents.y + surfaceClearance
                : surfaceClearance;
            item.transform.SetPositionAndRotation(
                spawnPoint.position + new Vector3(jitterX, verticalClearance, jitterZ),
                Quaternion.Euler(0f, yaw, 0f));
            item.CaptureSpawnPose();
        }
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

        List<WasteItem> completedReturns = new();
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
}
