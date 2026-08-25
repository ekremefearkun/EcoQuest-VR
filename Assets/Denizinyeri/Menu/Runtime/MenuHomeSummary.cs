using TMPro;
using UnityEngine;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Ana sayfadaki uc kutucuk: toplam yildiz, en iyi puan, oynanan bolum.
    /// Sayfa her acildiginda ve bir tur kaydedildiginde tazelenir.
    /// </summary>
    public sealed class MenuHomeSummary : MonoBehaviour
    {
        [SerializeField] private MainMenuController controller;
        [SerializeField] private TMP_Text starsValue;
        [SerializeField] private TMP_Text scoreValue;
        [SerializeField] private TMP_Text playedValue;

        public void Configure(MainMenuController menuController, TMP_Text stars, TMP_Text score, TMP_Text played)
        {
            controller = menuController;
            starsValue = stars;
            scoreValue = score;
            playedValue = played;
        }

        private void OnEnable()
        {
            MenuProgress.RecordChanged += OnRecordChanged;
            Refresh();
        }

        private void OnDisable()
        {
            MenuProgress.RecordChanged -= OnRecordChanged;
        }

        private void OnRecordChanged(string levelId) => Refresh();

        public void Refresh()
        {
            LevelCatalog catalog = controller != null ? controller.Catalog : null;
            if (catalog == null)
                return;

            int totalStars = MenuProgress.TotalStars(catalog);
            int bestScore = 0;
            int played = 0;

            foreach (LevelEntry entry in catalog.Entries)
            {
                LevelRecord record = MenuProgress.GetRecord(entry.Id);
                bestScore = Mathf.Max(bestScore, record.BestScore);
                if (record.HasResult)
                    played++;
            }

            if (starsValue != null)
                starsValue.text = $"{totalStars}/{catalog.Entries.Count * 3}";
            if (scoreValue != null)
                scoreValue.text = bestScore.ToString("0000");
            if (playedValue != null)
                playedValue.text = $"{played}/{catalog.Entries.Count}";
        }
    }
}
