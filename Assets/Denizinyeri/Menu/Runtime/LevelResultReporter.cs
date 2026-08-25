using Denizinyeri.Recycling;
using UnityEngine;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Oyun sahnesine konur. Menuden secilen zorlugu tur hedefine uygular ve tur
    /// bitince sonucu <see cref="MenuProgress"/> uzerine yazar. Oyun kodu menuyu
    /// tanimaz; bag bu tek yonlu bilesenle kurulur.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelResultReporter : MonoBehaviour
    {
        [SerializeField, Tooltip("Bos birakilirsa sahnedeki ilk RecyclingGameManager kullanilir.")]
        private RecyclingGameManager manager;

        [SerializeField, Tooltip("Bos birakilirsa menuden gelen bolum kimligi kullanilir.")]
        private string levelId = string.Empty;

        /// <summary>Menu bir bolum yuklerken buraya kimligi birakir.</summary>
        public static string PendingLevelId { get; set; }

        private string ResolvedLevelId => string.IsNullOrEmpty(levelId) ? PendingLevelId : levelId;

        private void Awake()
        {
            if (manager == null)
                manager = FindFirstObjectByType<RecyclingGameManager>(FindObjectsInactive.Include);
        }

        private void OnEnable()
        {
            if (manager == null)
                return;

            manager.SetThreeStarTarget(MenuSettings.ThreeStarSeconds(MenuSettings.Level));
            manager.RoundCompleted += OnRoundCompleted;
        }

        private void OnDisable()
        {
            if (manager != null)
                manager.RoundCompleted -= OnRoundCompleted;
        }

        private void OnRoundCompleted(RoundResult result)
        {
            string id = ResolvedLevelId;
            if (string.IsNullOrEmpty(id))
            {
                Debug.LogWarning("[Denizinyeri] Bolum kimligi yok, sonuc kaydedilmedi.");
                return;
            }

            MenuProgress.Record(id, result.Score, result.Stars);
        }
    }
}
