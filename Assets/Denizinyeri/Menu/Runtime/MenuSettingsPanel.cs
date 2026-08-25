using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Ayar sayfasindaki denetimleri <see cref="MenuSettings"/> ile eslestirir.
    /// Tek yon kural: kullanici denetimi oynatinca ayar yazilir, ayar disaridan
    /// degisince denetimler olay tetiklemeden tazelenir.
    /// </summary>
    public sealed class MenuSettingsPanel : MonoBehaviour
    {
        [Header("Ses")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private TMP_Text masterValue;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private TMP_Text musicValue;
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private TMP_Text effectsValue;

        [Header("Konfor")]
        [SerializeField] private SegmentedControl moveControl;
        [SerializeField] private SegmentedControl turnControl;
        [SerializeField] private SegmentedControl snapAngleControl;
        [SerializeField] private CanvasGroup snapAngleGroup;
        [SerializeField] private SegmentedControl vignetteControl;

        [Header("Oyun")]
        [SerializeField] private SegmentedControl handControl;
        [SerializeField] private SegmentedControl difficultyControl;
        [SerializeField] private SegmentedControl hintsControl;
        [SerializeField] private SegmentedControl hapticsControl;
        [SerializeField] private Slider heightSlider;
        [SerializeField] private TMP_Text heightValue;

        private bool refreshing;

        public void Configure(
            Slider master, TMP_Text masterLabel,
            Slider music, TMP_Text musicLabel,
            Slider effects, TMP_Text effectsLabel,
            SegmentedControl move, SegmentedControl turn, SegmentedControl snapAngle, CanvasGroup snapGroup,
            SegmentedControl vignette, SegmentedControl hand, SegmentedControl difficulty,
            SegmentedControl hints, SegmentedControl haptics,
            Slider height, TMP_Text heightLabel)
        {
            masterSlider = master;
            masterValue = masterLabel;
            musicSlider = music;
            musicValue = musicLabel;
            effectsSlider = effects;
            effectsValue = effectsLabel;
            moveControl = move;
            turnControl = turn;
            snapAngleControl = snapAngle;
            snapAngleGroup = snapGroup;
            vignetteControl = vignette;
            handControl = hand;
            difficultyControl = difficulty;
            hintsControl = hints;
            hapticsControl = haptics;
            heightSlider = height;
            heightValue = heightLabel;
        }

        private void Awake()
        {
            Bind(masterSlider, value => MenuSettings.MasterVolume = value);
            Bind(musicSlider, value => MenuSettings.MusicVolume = value);
            Bind(effectsSlider, value => MenuSettings.EffectsVolume = value);
            Bind(heightSlider, value => MenuSettings.HeightOffset = value);

            Bind(moveControl, index => MenuSettings.Move = (MoveStyle)index);
            Bind(turnControl, index => MenuSettings.Turn = (TurnStyle)index);
            Bind(snapAngleControl, index => MenuSettings.SnapTurnDegrees = MenuSettings.SnapTurnOptions[Mathf.Clamp(index, 0, MenuSettings.SnapTurnOptions.Length - 1)]);
            Bind(vignetteControl, index => MenuSettings.Vignette = (ComfortVignette)index);
            Bind(handControl, index => MenuSettings.Hand = (HandPreference)index);
            Bind(difficultyControl, index => MenuSettings.Level = (Difficulty)index);
            Bind(hintsControl, index => MenuSettings.ShowHints = index == 0);
            Bind(hapticsControl, index => MenuSettings.Haptics = index == 0);
        }

        private void OnEnable()
        {
            MenuSettings.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            MenuSettings.Changed -= Refresh;
        }

        /// <summary>Ayar sayfasindaki "Varsayılana dön" dugmesi.</summary>
        public void ResetToDefaults()
        {
            MenuSettings.ResetToDefaults();
            Refresh();
        }

        public void Refresh()
        {
            if (refreshing)
                return;

            refreshing = true;

            SetSlider(masterSlider, MenuSettings.MasterVolume);
            SetSlider(musicSlider, MenuSettings.MusicVolume);
            SetSlider(effectsSlider, MenuSettings.EffectsVolume);
            SetSlider(heightSlider, MenuSettings.HeightOffset);

            SetSegment(moveControl, (int)MenuSettings.Move);
            SetSegment(turnControl, (int)MenuSettings.Turn);
            SetSegment(snapAngleControl, SnapAngleIndex());
            SetSegment(vignetteControl, (int)MenuSettings.Vignette);
            SetSegment(handControl, (int)MenuSettings.Hand);
            SetSegment(difficultyControl, (int)MenuSettings.Level);
            SetSegment(hintsControl, MenuSettings.ShowHints ? 0 : 1);
            SetSegment(hapticsControl, MenuSettings.Haptics ? 0 : 1);

            if (masterValue != null)
                masterValue.text = Percent(MenuSettings.MasterVolume);
            if (musicValue != null)
                musicValue.text = Percent(MenuSettings.MusicVolume);
            if (effectsValue != null)
                effectsValue.text = Percent(MenuSettings.EffectsVolume);
            if (heightValue != null)
                heightValue.text = $"{MenuSettings.HeightOffset * 100f:+0;-0;0} cm";

            // Yumusak donuste snap acisinin bir anlami yok; secenek soluklastirilir.
            bool snapUsable = MenuSettings.Turn == TurnStyle.Snap;
            if (snapAngleGroup != null)
            {
                snapAngleGroup.alpha = snapUsable ? 1f : 0.35f;
                snapAngleGroup.interactable = snapUsable;
                snapAngleGroup.blocksRaycasts = snapUsable;
            }

            refreshing = false;
        }

        private static int SnapAngleIndex()
        {
            int degrees = MenuSettings.SnapTurnDegrees;
            for (int index = 0; index < MenuSettings.SnapTurnOptions.Length; index++)
            {
                if (MenuSettings.SnapTurnOptions[index] == degrees)
                    return index;
            }

            return 1;
        }

        private void Bind(Slider slider, System.Action<float> apply)
        {
            if (slider == null)
                return;

            slider.onValueChanged.AddListener(value =>
            {
                if (refreshing)
                    return;

                apply(value);
                Refresh();
            });
        }

        private void Bind(SegmentedControl control, System.Action<int> apply)
        {
            if (control == null)
                return;

            control.ValueChanged += index =>
            {
                if (refreshing)
                    return;

                apply(index);
                Refresh();
            };
        }

        private static void SetSlider(Slider slider, float value)
        {
            if (slider != null)
                slider.SetValueWithoutNotify(value);
        }

        private static void SetSegment(SegmentedControl control, int index)
        {
            if (control != null)
                control.SetValueWithoutNotify(index);
        }

        private static string Percent(float value) => $"%{Mathf.RoundToInt(value * 100f)}";
    }
}
