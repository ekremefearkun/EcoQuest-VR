using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Denizinyeri.Menu
{
    /// <summary>Bolum listesindeki tek kart. Kilit, yildiz ve en iyi puani gosterir.</summary>
    public sealed class MenuLevelCard : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text recordText;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private Image accentStripe;
        [SerializeField] private Button button;
        [SerializeField] private MenuButton menuButton;
        [SerializeField] private Image[] stars = new Image[3];

        [SerializeField] private Color starOnColor = new(1f, 0.79f, 0.24f);
        [SerializeField] private Color starOffColor = new(1f, 1f, 1f, 0.16f);

        public void Configure(
            TMP_Text title,
            TMP_Text description,
            TMP_Text record,
            TMP_Text state,
            Image stripe,
            Button cardButton,
            MenuButton hoverBehaviour,
            Image[] starIcons)
        {
            titleText = title;
            descriptionText = description;
            recordText = record;
            stateText = state;
            accentStripe = stripe;
            button = cardButton;
            menuButton = hoverBehaviour;
            stars = starIcons;
        }

        public void Bind(LevelEntry entry, MainMenuController controller, int totalStars)
        {
            if (entry == null)
                return;

            bool unlocked = LevelUnlockPolicy.IsUnlocked(entry, totalStars);
            bool loadable = MenuSceneLoader.CanLoad(entry);
            LevelRecord record = MenuProgress.GetRecord(entry.Id);

            if (titleText != null)
                titleText.text = entry.Title;
            if (descriptionText != null)
                descriptionText.text = entry.Description;
            if (accentStripe != null)
                accentStripe.color = unlocked ? entry.Accent : new Color(entry.Accent.r, entry.Accent.g, entry.Accent.b, 0.25f);

            if (recordText != null)
            {
                recordText.text = record.HasResult
                    ? $"EN İYİ {record.BestScore:0000}  •  {record.PlayCount} oyun"
                    : "Henüz oynanmadı";
            }

            for (int index = 0; index < stars.Length; index++)
            {
                if (stars[index] == null)
                    continue;

                stars[index].color = index < record.BestStars ? starOnColor : starOffColor;
            }

            string state = string.Empty;
            if (!unlocked)
                state = LevelUnlockPolicy.LockReason(entry, totalStars);
            else if (!loadable)
                state = "Build listesinde değil";

            if (stateText != null)
            {
                stateText.text = state;
                stateText.gameObject.SetActive(!string.IsNullOrEmpty(state));
            }

            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.interactable = unlocked && loadable;
                if (button.interactable)
                    button.onClick.AddListener(() => controller.LoadLevel(entry));
            }

            if (menuButton != null)
                menuButton.RefreshInteractableVisuals();
        }
    }
}
