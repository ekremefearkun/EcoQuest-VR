using System;
using UnityEngine;

namespace Denizinyeri.Menu
{
    /// <summary>Donus bicimi. Snap donus VR konforu icin varsayilandir.</summary>
    public enum TurnStyle
    {
        Snap = 0,
        Smooth = 1
    }

    /// <summary>Yer degistirme bicimi.</summary>
    public enum MoveStyle
    {
        TeleportOnly = 0,
        WalkOnly = 1,
        Both = 2
    }

    /// <summary>Hareket sirasinda gorus alanini daraltan konfor tuneli.</summary>
    public enum ComfortVignette
    {
        Off = 0,
        Light = 1,
        Strong = 2
    }

    public enum HandPreference
    {
        Right = 0,
        Left = 1
    }

    /// <summary>Tur suresi hedefini belirler; yildiz hesabi buna gore siklasir.</summary>
    public enum Difficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2
    }

    /// <summary>
    /// Menuden yapilan tum ayarlar. Deger degistiginde <see cref="Changed"/> tetiklenir;
    /// ses seviyeleri ve XR konfor ayarlari bu olaya abone olan bilesenlerce uygulanir.
    /// Kayit yeri <see cref="Store"/> uzerinden degistirilebilir (testler icin).
    /// </summary>
    public static class MenuSettings
    {
        private const string Prefix = "Denizinyeri.Menu.";

        public const float DefaultMasterVolume = 0.85f;
        public const float DefaultMusicVolume = 0.55f;
        public const float DefaultEffectsVolume = 1f;
        public const int DefaultSnapTurnDegrees = 45;
        public const float MinHeightOffset = -0.4f;
        public const float MaxHeightOffset = 0.4f;

        /// <summary>Menude sunulan snap donus acilari.</summary>
        public static readonly int[] SnapTurnOptions = { 30, 45, 60 };

        private static IMenuStore store;

        public static IMenuStore Store
        {
            get => store ??= new PlayerPrefsMenuStore();
            set
            {
                store = value;
                Changed?.Invoke();
            }
        }

        /// <summary>Herhangi bir ayar degistiginde tetiklenir.</summary>
        public static event Action Changed;

        public static float MasterVolume
        {
            get => GetFloat("MasterVolume", DefaultMasterVolume, 0f, 1f);
            set => SetFloat("MasterVolume", Mathf.Clamp01(value));
        }

        public static float MusicVolume
        {
            get => GetFloat("MusicVolume", DefaultMusicVolume, 0f, 1f);
            set => SetFloat("MusicVolume", Mathf.Clamp01(value));
        }

        public static float EffectsVolume
        {
            get => GetFloat("EffectsVolume", DefaultEffectsVolume, 0f, 1f);
            set => SetFloat("EffectsVolume", Mathf.Clamp01(value));
        }

        public static MoveStyle Move
        {
            get => (MoveStyle)GetEnum("Move", (int)MoveStyle.Both, 0, 2);
            set => SetInt("Move", (int)value);
        }

        public static TurnStyle Turn
        {
            get => (TurnStyle)GetEnum("Turn", (int)TurnStyle.Snap, 0, 1);
            set => SetInt("Turn", (int)value);
        }

        /// <summary>
        /// Snap donuste bir adimda donulen aci. Listede olmayan bir deger yazilirsa
        /// varsayilana duser: eski kayitlar ya da elle bozulmus prefs oyunu bozmasin.
        /// </summary>
        public static int SnapTurnDegrees
        {
            get
            {
                int stored = Store.GetInt(Prefix + "SnapTurn", DefaultSnapTurnDegrees);
                return IsSnapTurnOption(stored) ? stored : DefaultSnapTurnDegrees;
            }
            set => SetInt("SnapTurn", IsSnapTurnOption(value) ? value : DefaultSnapTurnDegrees);
        }

        public static ComfortVignette Vignette
        {
            get => (ComfortVignette)GetEnum("Vignette", (int)ComfortVignette.Light, 0, 2);
            set => SetInt("Vignette", (int)value);
        }

        public static HandPreference Hand
        {
            get => (HandPreference)GetEnum("Hand", (int)HandPreference.Right, 0, 1);
            set => SetInt("Hand", (int)value);
        }

        public static Difficulty Level
        {
            get => (Difficulty)GetEnum("Difficulty", (int)Difficulty.Normal, 0, 2);
            set => SetInt("Difficulty", (int)value);
        }

        /// <summary>Oyuncunun boyuna gore kamera yuksekligi duzeltmesi (metre).</summary>
        public static float HeightOffset
        {
            get => GetFloat("HeightOffset", 0f, MinHeightOffset, MaxHeightOffset);
            set => SetFloat("HeightOffset", Mathf.Clamp(value, MinHeightOffset, MaxHeightOffset));
        }

        public static bool ShowHints
        {
            get => Store.GetInt(Prefix + "ShowHints", 1) != 0;
            set => SetInt("ShowHints", value ? 1 : 0);
        }

        public static bool Haptics
        {
            get => Store.GetInt(Prefix + "Haptics", 1) != 0;
            set => SetInt("Haptics", value ? 1 : 0);
        }

        /// <summary>Zorluga gore uc yildiz icin hedeflenen tur suresi (saniye).</summary>
        public static float ThreeStarSeconds(Difficulty difficulty)
        {
            return difficulty switch
            {
                Difficulty.Easy => 180f,
                Difficulty.Hard => 75f,
                _ => 120f
            };
        }

        public static void ResetToDefaults()
        {
            string[] keys =
            {
                "MasterVolume", "MusicVolume", "EffectsVolume", "Move", "Turn",
                "SnapTurn", "Vignette", "Hand", "Difficulty", "HeightOffset",
                "ShowHints", "Haptics"
            };

            foreach (string key in keys)
                Store.DeleteKey(Prefix + key);

            Store.Save();
            Apply();
            Changed?.Invoke();
        }

        /// <summary>
        /// Ana ses seviyesini uygular. Muzik ve efekt seviyeleri kanal basina
        /// <see cref="VolumeChannel"/> tarafindan uygulanir.
        /// </summary>
        public static void Apply()
        {
            AudioListener.volume = MasterVolume;
        }

        /// <summary>Oyun hangi sahneden baslarsa baslasin ayarlar yuklenir.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnLaunch()
        {
            Apply();
        }

        private static bool IsSnapTurnOption(int value)
        {
            foreach (int option in SnapTurnOptions)
            {
                if (option == value)
                    return true;
            }

            return false;
        }

        private static float GetFloat(string key, float fallback, float min, float max)
        {
            return Mathf.Clamp(Store.GetFloat(Prefix + key, fallback), min, max);
        }

        private static int GetEnum(string key, int fallback, int min, int max)
        {
            int value = Store.GetInt(Prefix + key, fallback);
            return value < min || value > max ? fallback : value;
        }

        private static void SetFloat(string key, float value)
        {
            Store.SetFloat(Prefix + key, value);
            Store.Save();
            Apply();
            Changed?.Invoke();
        }

        private static void SetInt(string key, int value)
        {
            Store.SetInt(Prefix + key, value);
            Store.Save();
            Changed?.Invoke();
        }
    }
}
