using System;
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
    [SerializeField] private bool allowKeyboardReset = true;

    private int roundIndex;

    private void Start()
    {
        ResolveReferences();
        ScatterItems();
    }

    private void Update()
    {
        if (allowKeyboardReset && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            ResetRoundAndScatter();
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
            if (trashContainer != null)
                item.transform.SetParent(trashContainer, true);

            float jitterX = ((float)random.NextDouble() * 2f - 1f) * positionJitter;
            float jitterZ = ((float)random.NextDouble() * 2f - 1f) * positionJitter;
            float yaw = (float)random.NextDouble() * 360f;
            item.transform.SetPositionAndRotation(
                spawnPoint.position + new Vector3(jitterX, 0f, jitterZ),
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
}
