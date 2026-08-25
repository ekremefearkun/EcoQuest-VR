using System;
using System.Collections.Generic;
using UnityEngine;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Menude listelenen bir bolum. Sahne adiyla yuklenir, yani sahnenin
    /// Build Settings listesinde olmasi gerekir; olmayan sahne kartta
    /// "build listesinde degil" olarak isaretlenir ve tiklanamaz.
    /// </summary>
    [Serializable]
    public sealed class LevelEntry
    {
        [SerializeField, Tooltip("Kayit anahtari. Degistirilirse o bolumun skorlari sifirdan baslar.")]
        private string id = "level";

        [SerializeField] private string title = "Bölüm";
        [SerializeField, TextArea(2, 4)] private string description = string.Empty;

        [SerializeField, Tooltip("Sahne dosyasinin adi (uzantisiz).")]
        private string sceneName = string.Empty;

        [SerializeField, Tooltip("Kart rengi; kategori renkleriyle uyumlu olsun.")]
        private Color accent = new(0.16f, 0.78f, 0.55f);

        [SerializeField, Min(0), Tooltip("Bu bolumun acilmasi icin gereken toplam yildiz.")]
        private int requiredStars;

        [SerializeField, Tooltip("Kapaliysa kart 'yakinda' olarak gosterilir.")]
        private bool playable = true;

        public string Id => id;
        public string Title => title;
        public string Description => description;
        public string SceneName => sceneName;
        public Color Accent => accent;
        public int RequiredStars => Mathf.Max(0, requiredStars);
        public bool Playable => playable;

        public LevelEntry() { }

        public LevelEntry(string id, string title, string description, string sceneName, Color accent, int requiredStars, bool playable)
        {
            this.id = id;
            this.title = title;
            this.description = description;
            this.sceneName = sceneName;
            this.accent = accent;
            this.requiredStars = requiredStars;
            this.playable = playable;
        }
    }

    /// <summary>Menunun bolum listesi. Yeni bolum eklemek icin tek dokunulacak yer.</summary>
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "Denizinyeri/Bölüm Listesi")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [SerializeField] private List<LevelEntry> entries = new();

        public IReadOnlyList<LevelEntry> Entries => entries;

        public LevelEntry Find(string levelId)
        {
            if (string.IsNullOrEmpty(levelId))
                return null;

            foreach (LevelEntry entry in entries)
            {
                if (entry != null && entry.Id == levelId)
                    return entry;
            }

            return null;
        }

        public int IndexOf(string levelId)
        {
            for (int index = 0; index < entries.Count; index++)
            {
                if (entries[index] != null && entries[index].Id == levelId)
                    return index;
            }

            return -1;
        }

        /// <summary>Kilidi acik ilk oynanabilir bolum; "Oyna" dugmesinin varsayilani.</summary>
        public LevelEntry FirstPlayable(int totalStars)
        {
            foreach (LevelEntry entry in entries)
            {
                if (entry != null && LevelUnlockPolicy.IsUnlocked(entry, totalStars))
                    return entry;
            }

            return entries.Count > 0 ? entries[0] : null;
        }

        public void SetEntries(IEnumerable<LevelEntry> newEntries)
        {
            entries.Clear();
            if (newEntries == null)
                return;

            foreach (LevelEntry entry in newEntries)
            {
                if (entry != null)
                    entries.Add(entry);
            }
        }
    }

    /// <summary>Kilit kurali tek yerde ve saf: testten gecirilebilsin diye ayri tutuldu.</summary>
    public static class LevelUnlockPolicy
    {
        public static bool IsUnlocked(LevelEntry entry, int totalStars)
        {
            if (entry == null || !entry.Playable)
                return false;

            return totalStars >= entry.RequiredStars;
        }

        /// <summary>Kilitli bir bolum icin kullaniciya gosterilecek aciklama.</summary>
        public static string LockReason(LevelEntry entry, int totalStars)
        {
            if (entry == null)
                return string.Empty;

            if (!entry.Playable)
                return "Yakında";

            int missing = entry.RequiredStars - totalStars;
            return missing > 0 ? $"{missing} yıldız daha gerekli" : string.Empty;
        }
    }
}
