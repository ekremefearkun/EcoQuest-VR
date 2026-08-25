using Denizinyeri.Recycling;
using UnityEngine;

public sealed class RecyclingScoreEnvironmentAdapter : MonoBehaviour
{
    [SerializeField] private RecyclingGameManager recyclingGameManager;
    [SerializeField] private EnvironmentHealthController environmentHealth;
    [SerializeField, Min(0)] private int expectedItemCount;

    private int previousCorrectCount;
    private int previousIncorrectCount;
    private int totalItemCount;
    private bool initialized;

    public void Configure(
        RecyclingGameManager gameManager,
        EnvironmentHealthController healthController,
        int expectedCount = 0)
    {
        recyclingGameManager = gameManager;
        environmentHealth = healthController;
        expectedItemCount = Mathf.Max(0, expectedCount);
    }

    private void Start()
    {
        ResolveReferences();
        TryInitializeRound();
    }

    private void Update()
    {
        if (recyclingGameManager == null || environmentHealth == null)
        {
            ResolveReferences();
            return;
        }

        if (!initialized)
        {
            TryInitializeRound();
            return;
        }

        int correctCount = recyclingGameManager.CorrectCount;
        int incorrectCount = recyclingGameManager.IncorrectCount;
        int actualTotal = recyclingGameManager.TotalItemCount;
        int currentTotal = GetEffectiveItemCount();

        if (actualTotal <= 0 || currentTotal <= 0)
            return;

        if (correctCount < previousCorrectCount || incorrectCount < previousIncorrectCount)
        {
            totalItemCount = currentTotal;
            previousCorrectCount = correctCount;
            previousIncorrectCount = incorrectCount;
            environmentHealth.ResetHealth();
            environmentHealth.SetUnsortedTrashCount(Mathf.Max(0, totalItemCount - correctCount));
            return;
        }

        if (currentTotal != totalItemCount)
            totalItemCount = currentTotal;

        int correctDelta = correctCount - previousCorrectCount;
        int incorrectDelta = incorrectCount - previousIncorrectCount;
        if (correctDelta != 0 || incorrectDelta != 0)
        {
            float impactPerAttempt = 1f / Mathf.Max(1, totalItemCount);
            environmentHealth.ApplyHealthDelta((correctDelta - incorrectDelta) * impactPerAttempt);
        }

        previousCorrectCount = correctCount;
        previousIncorrectCount = incorrectCount;
        environmentHealth.SetUnsortedTrashCount(Mathf.Max(0, totalItemCount - correctCount));
    }

    private void ResolveReferences()
    {
        if (recyclingGameManager == null)
            recyclingGameManager = FindFirstObjectByType<RecyclingGameManager>();
        if (environmentHealth == null)
            environmentHealth = GetComponent<EnvironmentHealthController>();
    }

    private void TryInitializeRound()
    {
        if (recyclingGameManager == null || environmentHealth == null)
            return;

        int actualTotal = recyclingGameManager.TotalItemCount;
        int currentTotal = GetEffectiveItemCount();
        if (actualTotal <= 0 || currentTotal <= 0)
            return;

        totalItemCount = currentTotal;
        previousCorrectCount = recyclingGameManager.CorrectCount;
        previousIncorrectCount = recyclingGameManager.IncorrectCount;
        environmentHealth.SetUnsortedTrashCount(
            Mathf.Max(0, totalItemCount - previousCorrectCount));
        initialized = true;
    }

    private int GetEffectiveItemCount()
    {
        return expectedItemCount > 0
            ? expectedItemCount
            : recyclingGameManager.TotalItemCount;
    }
}
