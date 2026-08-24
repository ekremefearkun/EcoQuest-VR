using Denizinyeri.Recycling;
using TMPro;
using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class CanteenRecyclingHUD : MonoBehaviour
{
    [SerializeField] private RecyclingGameManager recyclingGameManager;
    [SerializeField] private EnvironmentHealthController environmentHealth;
    [SerializeField] private TMP_Text summaryText;
    [SerializeField] private TMP_Text statusText;

    private int previousCorrectCount = -1;
    private int previousIncorrectCount = -1;
    private int previousRemainingCount = -1;
    private int previousHealthPercent = -1;

    public void Configure(
        RecyclingGameManager manager,
        EnvironmentHealthController health,
        TMP_Text summary,
        TMP_Text status)
    {
        recyclingGameManager = manager;
        environmentHealth = health;
        summaryText = summary;
        statusText = status;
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

        int total = recyclingGameManager.TotalItemCount;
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
        summaryText.color = Color.Lerp(new Color(1f, 0.2f, 0.12f), new Color(0.2f, 1f, 0.42f), environmentHealth.Health);

        if (statusText != null)
        {
            if (recyclingGameManager.IsRoundComplete)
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
