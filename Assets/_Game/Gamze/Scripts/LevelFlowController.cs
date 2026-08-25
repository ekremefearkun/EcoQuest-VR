using System.Collections;
using Denizinyeri.Recycling;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class LevelFlowController : MonoBehaviour
{
    [SerializeField] private RecyclingGameManager recyclingGameManager;
    [SerializeField] private EnvironmentHealthController environmentHealth;
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private TMP_Text completionText;
    [SerializeField] private string nextSceneName;
    [SerializeField] private bool finalLevel;
    [SerializeField, Min(0.5f)] private float transitionDelay = 5f;

    private bool transitionStarted;

    public void Configure(
        RecyclingGameManager manager,
        EnvironmentHealthController health,
        GameObject panel,
        TMP_Text message,
        string nextScene,
        bool isFinalLevel,
        float delay = 5f)
    {
        recyclingGameManager = manager;
        environmentHealth = health;
        completionPanel = panel;
        completionText = message;
        nextSceneName = nextScene;
        finalLevel = isFinalLevel;
        transitionDelay = Mathf.Max(0.5f, delay);
    }

    private void OnEnable()
    {
        if (recyclingGameManager == null)
            recyclingGameManager = FindFirstObjectByType<RecyclingGameManager>();
        if (environmentHealth == null)
            environmentHealth = FindFirstObjectByType<EnvironmentHealthController>();

        if (recyclingGameManager != null)
            recyclingGameManager.RoundCompleted += HandleRoundCompleted;
        if (completionPanel != null)
            completionPanel.SetActive(false);
    }

    private void OnDisable()
    {
        if (recyclingGameManager != null)
            recyclingGameManager.RoundCompleted -= HandleRoundCompleted;
    }

    private void HandleRoundCompleted(RoundResult result)
    {
        if (!transitionStarted)
            StartCoroutine(CompleteLevel());
    }

    private IEnumerator CompleteLevel()
    {
        transitionStarted = true;
        Time.timeScale = 1f;
        environmentHealth?.SetHealth(1f);

        if (completionText != null)
        {
            completionText.text = finalLevel
                ? "TEBRIKLER!\nTUM LEVELLERI TAMAMLADIN\nANA MENUYE DONULUYOR"
                : "TEBRIKLER!\nTUM COPLER TEMIZLENDI\nSONRAKI LEVELE GECILIYOR";
        }
        if (completionPanel != null)
            completionPanel.SetActive(true);

        yield return new WaitForSecondsRealtime(transitionDelay);
        Time.timeScale = 1f;
        SceneManager.LoadScene(nextSceneName);
    }
}
