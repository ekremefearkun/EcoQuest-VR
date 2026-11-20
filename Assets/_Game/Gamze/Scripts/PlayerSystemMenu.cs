using Denizinyeri.Menu;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class PlayerSystemMenu : MonoBehaviour
{
    // Legacy key written by older builds; migrated once into MenuSettings.MasterVolume.
    private const string LegacyVolumePreferenceKey = "MasterVolume";

    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject quitConfirmationPanel;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button confirmQuitButton;
    [SerializeField] private Button cancelQuitButton;
    [SerializeField] private Slider volumeSlider;

    private InputAction toggleMenuAction;
    private bool menuVisible;

    public void Configure(
        GameObject menu,
        GameObject confirmation,
        Button restart,
        Button mainMenu,
        Button quit,
        Button confirmQuit,
        Button cancelQuit,
        Slider volume)
    {
        menuPanel = menu;
        quitConfirmationPanel = confirmation;
        restartButton = restart;
        mainMenuButton = mainMenu;
        quitButton = quit;
        confirmQuitButton = confirmQuit;
        cancelQuitButton = cancelQuit;
        volumeSlider = volume;
    }

    private void Awake()
    {
        toggleMenuAction = new InputAction("Toggle System Menu", InputActionType.Button);
        toggleMenuAction.AddBinding("<XRController>{RightHand}/primaryButton");
        toggleMenuAction.AddBinding("<Gamepad>/buttonSouth");
        toggleMenuAction.AddBinding("<Keyboard>/escape");
        toggleMenuAction.performed += _ => ToggleMenu();

        // Explicit Unity null checks: the ?. operator bypasses UnityEngine.Object's
        // overloaded == and throws on unassigned/destroyed serialized references.
        AddClickListener(restartButton, RestartLevel);
        AddClickListener(mainMenuButton, ReturnToMainMenu);
        AddClickListener(quitButton, ShowQuitConfirmation);
        AddClickListener(confirmQuitButton, QuitGame);
        AddClickListener(cancelQuitButton, HideQuitConfirmation);

        // The main menu (MenuSettings) owns master volume. This in-level slider used to
        // keep its own PlayerPrefs key and overwrote the menu value on every level load.
        if (PlayerPrefs.HasKey(LegacyVolumePreferenceKey))
        {
            MenuSettings.MasterVolume = PlayerPrefs.GetFloat(LegacyVolumePreferenceKey, MenuSettings.MasterVolume);
            PlayerPrefs.DeleteKey(LegacyVolumePreferenceKey);
        }

        float savedVolume = MenuSettings.MasterVolume;
        AudioListener.volume = savedVolume;
        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(savedVolume);
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        SetPanelActive(menuPanel, false);
        SetPanelActive(quitConfirmationPanel, false);
    }

    private static void AddClickListener(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
            button.onClick.AddListener(action);
    }

    private static void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null)
            panel.SetActive(active);
    }

    private void OnEnable()
    {
        toggleMenuAction?.Enable();
    }

    private void OnDisable()
    {
        toggleMenuAction?.Disable();
        if (menuVisible)
            Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        toggleMenuAction?.Dispose();
        Time.timeScale = 1f;
    }

    public void ToggleMenu()
    {
        menuVisible = !menuVisible;
        SetPanelActive(menuPanel, menuVisible);
        if (!menuVisible)
            SetPanelActive(quitConfirmationPanel, false);
        Time.timeScale = menuVisible ? 0f : 1f;
    }

    private void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("LoginScene");
    }

    private void ShowQuitConfirmation()
    {
        SetPanelActive(quitConfirmationPanel, true);
    }

    private void HideQuitConfirmation()
    {
        SetPanelActive(quitConfirmationPanel, false);
    }

    private void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();
    }

    private void SetVolume(float value)
    {
        // MenuSettings saves, applies AudioListener.volume and notifies listeners.
        MenuSettings.MasterVolume = value;
    }
}
