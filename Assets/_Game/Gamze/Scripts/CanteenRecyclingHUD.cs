using Denizinyeri.Recycling;
using TMPro;
using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class CanteenRecyclingHUD : MonoBehaviour
{
    private static readonly Color CriticalColor = new(1f, 0.34f, 0.24f);
    private static readonly Color HealthyColor = new(0.42f, 0.91f, 0.68f);

    [SerializeField] private RecyclingGameManager recyclingGameManager;
    [SerializeField] private EnvironmentHealthController environmentHealth;
    [SerializeField] private TMP_Text summaryText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField, Min(0)] private int expectedItemCount;

    private int previousCorrectCount = -1;
    private int previousIncorrectCount = -1;
    private int previousRemainingCount = -1;
    private int previousHealthPercent = -1;

    public void Configure(
        RecyclingGameManager manager,
        EnvironmentHealthController health,
        TMP_Text summary,
        TMP_Text status,
        int expectedCount = 0)
    {
        recyclingGameManager = manager;
        environmentHealth = health;
        summaryText = summary;
        statusText = status;
        expectedItemCount = Mathf.Max(0, expectedCount);
    }

    private void Start()
    {
        ResolveReferences();
        Refresh(true);
    }

    private void Update()
    {
        ResolveReferences();
        Refresh(false);
    }

    private void Refresh(bool force)
    {
        if (recyclingGameManager == null || environmentHealth == null || summaryText == null)
            return;

        int total = expectedItemCount > 0
            ? expectedItemCount
            : recyclingGameManager.TotalItemCount;
        int correct = recyclingGameManager.CorrectCount;
        int incorrect = recyclingGameManager.IncorrectCount;
        int remaining = Mathf.Max(0, total - correct);
        int healthPercent = Mathf.RoundToInt(environmentHealth.Health * 100f);
        int stage = Mathf.Clamp(Mathf.FloorToInt((1f - environmentHealth.Health) * 4f) + 1, 1, 4);

        if (!force &&
            correct == previousCorrectCount &&
            incorrect == previousIncorrectCount &&
            remaining == previousRemainingCount &&
            healthPercent == previousHealthPercent)
        {
            return;
        }

        summaryText.text =
            "GERI DONUSUM DURUMU\n" +
            $"DOGRU  {correct}     YANLIS  {incorrect}\n" +
            $"KALAN  {remaining}/{total}\n" +
            $"CEVRE  %{healthPercent}     ASAMA  {stage}/4";
        summaryText.color = Color.Lerp(CriticalColor, HealthyColor, environmentHealth.Health);

        if (statusText != null)
        {
            if (total > 0 && correct >= total)
                statusText.text = "TUR TAMAMLANDI - CEVRE IYILESIYOR";
            else if (incorrect > previousIncorrectCount && previousIncorrectCount >= 0)
                statusText.text = "YANLIS KUTU - CEVRE KOTULESIYOR";
            else if (correct > previousCorrectCount && previousCorrectCount >= 0)
                statusText.text = "DOGRU AYRISTIRMA - CEVRE IYILESIYOR";
            else
                statusText.text = "ATIKLARI DOGRU KUTULARA BIRAK";
        }

        previousCorrectCount = correct;
        previousIncorrectCount = incorrect;
        previousRemainingCount = remaining;
        previousHealthPercent = healthPercent;
    }

    private void ResolveReferences()
    {
        if (recyclingGameManager == null)
            recyclingGameManager = FindFirstObjectByType<RecyclingGameManager>();
        if (environmentHealth == null)
            environmentHealth = FindFirstObjectByType<EnvironmentHealthController>();
    }
}
