using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class PlayerSystemMenu : MonoBehaviour
{
    private const string VolumePreferenceKey = "MasterVolume";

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

        restartButton?.onClick.AddListener(RestartLevel);
        mainMenuButton?.onClick.AddListener(ReturnToMainMenu);
        quitButton?.onClick.AddListener(ShowQuitConfirmation);
        confirmQuitButton?.onClick.AddListener(QuitGame);
        cancelQuitButton?.onClick.AddListener(HideQuitConfirmation);

        float savedVolume = PlayerPrefs.GetFloat(VolumePreferenceKey, 1f);
        AudioListener.volume = savedVolume;
        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(savedVolume);
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        menuPanel?.SetActive(false);
        quitConfirmationPanel?.SetActive(false);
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
        menuPanel?.SetActive(menuVisible);
        if (!menuVisible)
            quitConfirmationPanel?.SetActive(false);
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
        quitConfirmationPanel?.SetActive(true);
    }

    private void HideQuitConfirmation()
    {
        quitConfirmationPanel?.SetActive(false);
    }

    private void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();
    }

    private void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumePreferenceKey, value);
        PlayerPrefs.Save();
    }
}
