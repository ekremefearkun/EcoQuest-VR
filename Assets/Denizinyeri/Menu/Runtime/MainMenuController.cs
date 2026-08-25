using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Menunun beyni: sayfa gecisleri, geri yigini, ozet bilgiler ve cikis.
    /// Dugmeler bu bilesenin metotlarina baglanir; sayfa kimlikleri metin oldugu
    /// icin yeni sayfa eklemek kod degisikligi gerektirmez.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        public const string HomePageId = "home";

        [SerializeField] private List<MenuPage> pages = new();
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private MenuSceneLoader sceneLoader;

        [Header("Ust serit")]
        [SerializeField] private TMP_Text headerTitle;
        [SerializeField] private GameObject backButton;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private TMP_Text statusText;

        private readonly List<string> history = new();
        private MenuPage current;
        private bool runtimeButtonsBound;

        public LevelCatalog Catalog => catalog;
        public MenuSceneLoader SceneLoader => sceneLoader;

        public void Configure(IEnumerable<MenuPage> menuPages, LevelCatalog levelCatalog, MenuSceneLoader loader, TMP_Text header, GameObject back, TMP_Text summary, TMP_Text status)
        {
            pages.Clear();
            pages.AddRange(menuPages);
            catalog = levelCatalog;
            sceneLoader = loader;
            headerTitle = header;
            backButton = back;
            summaryText = summary;
            statusText = status;
        }

        private void Start()
        {
            BindRuntimeButtons();

            foreach (MenuPage page in pages)
                page.SetOpen(false, true);

            ShowPage(HomePageId, resetHistory: true, instant: true);
            RefreshSummary();
        }

        /// <summary>
        /// Menu sahnesi Editor'de uretilirken AddListener ile eklenen dinleyiciler
        /// sahneye serialize edilmez. Statik menu dugmelerini oyun baslarken bagla;
        /// boylece XR, simulator ve fare ayni Button.onClick yolunu kullanir.
        /// </summary>
        private void BindRuntimeButtons()
        {
            if (runtimeButtonsBound)
                return;

            runtimeButtonsBound = true;

            if (backButton != null && backButton.TryGetComponent(out Button back))
                back.onClick.AddListener(Back);

            MenuPage home = Find(HomePageId);
            if (home != null)
            {
                foreach (Button button in home.GetComponentsInChildren<Button>(true))
                {
                    TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                    string text = label != null ? label.text.Trim().ToUpperInvariant() : string.Empty;

                    if (text == "OYNA")
                        button.onClick.AddListener(PlayDefaultLevel);
                    else if (text.Contains("BÖLÜMLER"))
                        button.onClick.AddListener(() => ShowPage("levels"));
                    else if (text.Contains("NASIL OYNANIR"))
                        button.onClick.AddListener(() => ShowPage("howto"));
                    else if (text.Contains("AYARLAR"))
                        button.onClick.AddListener(() => ShowPage("settings"));
                    else if (text.Contains("EMEĞİ GEÇENLER"))
                        button.onClick.AddListener(() => ShowPage("credits"));
                    else if (text.Contains("ÇIKIŞ"))
                        button.onClick.AddListener(() => ShowPage("quit"));
                }
            }

            MenuPage quit = Find("quit");
            if (quit != null)
            {
                foreach (Button button in quit.GetComponentsInChildren<Button>(true))
                {
                    TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                    string text = label != null ? label.text.Trim().ToUpperInvariant() : string.Empty;
                    if (text == "EVET")
                        button.onClick.AddListener(QuitGame);
                    else if (text == "HAYIR")
                        button.onClick.AddListener(Back);
                }
            }
        }

        private void OnEnable()
        {
            MenuProgress.RecordChanged += OnRecordChanged;
        }

        private void OnDisable()
        {
            MenuProgress.RecordChanged -= OnRecordChanged;
        }

        private void OnRecordChanged(string levelId) => RefreshSummary();

        public void ShowPage(string pageId) => ShowPage(pageId, resetHistory: false, instant: false);

        public void ShowPage(string pageId, bool resetHistory, bool instant)
        {
            MenuPage target = Find(pageId);
            if (target == null)
            {
                Debug.LogWarning($"[Denizinyeri] Menu sayfasi bulunamadi: {pageId}");
                return;
            }

            if (resetHistory)
                history.Clear();
            else if (current != null && current != target)
                history.Add(current.PageId);

            foreach (MenuPage page in pages)
                page.SetOpen(page == target, instant);

            current = target;
            UpdateHeader();
            SetStatus(string.Empty);
        }

        /// <summary>Geri: yigin bosalinca ana sayfaya doner.</summary>
        public void Back()
        {
            if (history.Count == 0)
            {
                if (current != null && current.PageId != HomePageId)
                    ShowPage(HomePageId, resetHistory: true, instant: false);
                return;
            }

            string previous = history[^1];
            history.RemoveAt(history.Count - 1);

            MenuPage target = Find(previous);
            if (target == null)
                return;

            foreach (MenuPage page in pages)
                page.SetOpen(page == target, false);

            current = target;
            UpdateHeader();
        }

        /// <summary>"Oyna": katalogdaki ilk oynanabilir bolumu baslatir.</summary>
        public void PlayDefaultLevel()
        {
            if (catalog == null)
                return;

            int totalStars = MenuProgress.TotalStars(catalog);
            LoadLevel(catalog.FirstPlayable(totalStars));
        }

        public void LoadLevel(LevelEntry entry)
        {
            if (entry == null || sceneLoader == null)
                return;

            int totalStars = MenuProgress.TotalStars(catalog);
            if (!LevelUnlockPolicy.IsUnlocked(entry, totalStars))
            {
                SetStatus(LevelUnlockPolicy.LockReason(entry, totalStars));
                return;
            }

            sceneLoader.Load(entry);
        }

        public void ResetProgress()
        {
            MenuProgress.ResetAll(catalog);
            SetStatus("İlerleme sıfırlandı.");
            RefreshSummary();
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void RefreshSummary()
        {
            if (summaryText == null || catalog == null)
                return;

            int totalStars = MenuProgress.TotalStars(catalog);
            int maxStars = catalog.Entries.Count * 3;
            int bestScore = 0;
            int played = 0;

            foreach (LevelEntry entry in catalog.Entries)
            {
                LevelRecord record = MenuProgress.GetRecord(entry.Id);
                bestScore = Mathf.Max(bestScore, record.BestScore);
                if (record.HasResult)
                    played++;
            }

            summaryText.text = $"★ {totalStars}/{maxStars}     EN İYİ PUAN {bestScore:0000}     OYNANAN {played}/{catalog.Entries.Count}";
        }

        public void SetStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
        }

        private void UpdateHeader()
        {
            if (headerTitle != null && current != null)
                headerTitle.text = string.IsNullOrEmpty(current.Title) ? string.Empty : current.Title;

            if (backButton != null)
                backButton.SetActive(current != null && current.ShowBackButton);
        }

        private MenuPage Find(string pageId)
        {
            foreach (MenuPage page in pages)
            {
                if (page != null && page.PageId == pageId)
                    return page;
            }

            return null;
        }
    }
}
