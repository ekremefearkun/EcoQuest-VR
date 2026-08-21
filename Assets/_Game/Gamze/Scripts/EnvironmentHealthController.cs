using UnityEngine;
using UnityEngine.Events;

public sealed class EnvironmentHealthController : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float startingHealth = 1f;
    [SerializeField, Min(0f)] private float correctSortReward = 0.12f;
    [SerializeField, Min(0f)] private float wrongSortPenalty = 0.18f;
    [SerializeField, Min(0f)] private float unresolvedPollutionPerSecond = 0.006f;
    [SerializeField, Min(0f)] private float cleanRecoveryPerSecond = 0.04f;
    [SerializeField] private ClimateTerrainController[] mountainControllers;
    [SerializeField] private LakePollutionController lakeController;
    [SerializeField] private UnityEvent<float> onHealthChanged;

    private float health;
    private int unsortedTrashCount;
    private int discoveredTrashCount;
    private float lastAppliedPollution = -1f;

    public float Health => health;
    public float Pollution => 1f - health;
    public int UnsortedTrashCount => unsortedTrashCount;

    private void Awake()
    {
        health = Mathf.Clamp01(startingHealth);
    }

    private void Start()
    {
        ResolveEnvironmentControllers();
        ApplyEnvironmentState(true);
    }

    private void Update()
    {
        if (unsortedTrashCount > 0)
        {
            float trashMultiplier = 1f + Mathf.Max(0, unsortedTrashCount - 1) * 0.1f;
            SetHealth(health - unresolvedPollutionPerSecond * trashMultiplier * Time.deltaTime);
        }
        else if (discoveredTrashCount > 0)
        {
            SetHealth(health + cleanRecoveryPerSecond * Time.deltaTime);
        }
    }

    public void RegisterCorrectSort()
    {
        SetHealth(health + correctSortReward);
    }

    public void RegisterWrongSort()
    {
        SetHealth(health - wrongSortPenalty);
    }

    public void ApplyHealthDelta(float delta)
    {
        SetHealth(health + delta);
    }

    public void ResetHealth()
    {
        health = Mathf.Clamp01(startingHealth);
        ApplyEnvironmentState(true);
        onHealthChanged?.Invoke(health);
    }

    public void SetUnsortedTrashCount(int count)
    {
        unsortedTrashCount = Mathf.Max(0, count);
        discoveredTrashCount = Mathf.Max(discoveredTrashCount, unsortedTrashCount);
    }

    public void SetHealth(float value)
    {
        float clampedValue = Mathf.Clamp01(value);
        if (Mathf.Approximately(health, clampedValue))
            return;

        health = clampedValue;
        ApplyEnvironmentState(false);
        onHealthChanged?.Invoke(health);
    }

    private void ResolveEnvironmentControllers()
    {
        if (mountainControllers == null || mountainControllers.Length == 0)
        {
            mountainControllers = FindObjectsByType<ClimateTerrainController>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
        }

        if (lakeController == null)
            lakeController = FindFirstObjectByType<LakePollutionController>();
    }

    private void ApplyEnvironmentState(bool force)
    {
        float pollution = Pollution;
        if (!force && Mathf.Abs(lastAppliedPollution - pollution) < 0.0001f)
            return;

        lastAppliedPollution = pollution;
        foreach (ClimateTerrainController mountainController in mountainControllers)
        {
            if (mountainController != null)
                mountainController.SetEnvironmentPollution(pollution);
        }

        if (lakeController != null)
            lakeController.SetEnvironmentPollution(pollution);
    }
}
