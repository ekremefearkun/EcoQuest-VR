using System;
using UnityEngine;

namespace Denizinyeri.Menu
{
    /// <summary>Bir bolumun kayitli en iyi sonucu.</summary>
    public readonly struct LevelRecord
    {
        public LevelRecord(int bestScore, int bestStars, int playCount)
        {
            BestScore = bestScore;
            BestStars = bestStars;
            PlayCount = playCount;
        }

        public int BestScore { get; }
        public int BestStars { get; }
        public int PlayCount { get; }

        public bool HasResult => PlayCount > 0;
    }

    /// <summary>
    /// Bolum sonuclarinin kalici kaydi. Menu, kilit ve yildiz gostergelerini
    /// buradan okur; oyun sahnesindeki <see cref="LevelResultReporter"/> yazar.
    /// </summary>
    public static class MenuProgress
    {
        private const string Prefix = "Denizinyeri.Progress.";

        /// <summary>Kayit degistiginde tetiklenir (bolum kimligi ile).</summary>
        public static event Action<string> RecordChanged;

        public static LevelRecord GetRecord(string levelId)
        {
            if (string.IsNullOrEmpty(levelId))
                return default;

            IMenuStore store = MenuSettings.Store;
            return new LevelRecord(
                store.GetInt(Key(levelId, "Score"), 0),
                Mathf.Clamp(store.GetInt(Key(levelId, "Stars"), 0), 0, 3),
                store.GetInt(Key(levelId, "Plays"), 0));
        }

        /// <summary>
        /// Tur sonucunu isler. Puan ve yildiz yalnizca oncekinden iyiyse guncellenir,
        /// oynama sayaci her turda artar.
        /// </summary>
        public static LevelRecord Record(string levelId, int score, int stars)
        {
            if (string.IsNullOrEmpty(levelId))
                return default;

            IMenuStore store = MenuSettings.Store;
            LevelRecord previous = GetRecord(levelId);

            int bestScore = Mathf.Max(previous.BestScore, Mathf.Max(0, score));
            int bestStars = Mathf.Max(previous.BestStars, Mathf.Clamp(stars, 0, 3));
            int playCount = previous.PlayCount + 1;

            store.SetInt(Key(levelId, "Score"), bestScore);
            store.SetInt(Key(levelId, "Stars"), bestStars);
            store.SetInt(Key(levelId, "Plays"), playCount);
            store.Save();

            RecordChanged?.Invoke(levelId);
            return new LevelRecord(bestScore, bestStars, playCount);
        }

        /// <summary>Son oynanan bolum; ana menudeki "Devam et" bunu kullanir.</summary>
        public static string LastPlayedLevelId => MenuSettings.Store.GetString(Prefix + "LastLevel", string.Empty);

        public static void SetLastPlayed(string levelId)
        {
            if (string.IsNullOrEmpty(levelId))
                return;

            MenuSettings.Store.SetString(Prefix + "LastLevel", levelId);
            MenuSettings.Store.Save();
        }

        public static int TotalStars(LevelCatalog catalog)
        {
            if (catalog == null)
                return 0;

            int total = 0;
            foreach (LevelEntry entry in catalog.Entries)
                total += GetRecord(entry.Id).BestStars;

            return total;
        }

        public static void ResetAll(LevelCatalog catalog)
        {
            if (catalog == null)
                return;

            IMenuStore store = MenuSettings.Store;
            foreach (LevelEntry entry in catalog.Entries)
            {
                store.DeleteKey(Key(entry.Id, "Score"));
                store.DeleteKey(Key(entry.Id, "Stars"));
                store.DeleteKey(Key(entry.Id, "Plays"));
            }

            store.DeleteKey(Prefix + "LastLevel");
            store.Save();
            TutorialProgress.Reset(); // a full reset offers the tutorial again
            RecordChanged?.Invoke(null);
        }

        private static string Key(string levelId, string field) => $"{Prefix}{levelId}.{field}";
    }
}
