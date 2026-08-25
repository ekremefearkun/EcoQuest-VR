using UnityEngine;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Menunun tek bir sayfasi. Gorunurluk CanvasGroup ile yapilir: kapali sayfa
    /// hem gorunmez hem de isin hedefi olmaz, yani arkadaki dugmeye basilamaz.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class MenuPage : MonoBehaviour
    {
        [SerializeField, Tooltip("MainMenuController bu adla sayfayi acar.")]
        private string pageId = "page";

        [SerializeField, Tooltip("Ust seritte gorunecek baslik.")]
        private string title = string.Empty;

        [SerializeField, Tooltip("Geri dugmesi bu sayfada gorunsun mu.")]
        private bool showBackButton = true;

        [SerializeField, Min(0f)] private float fadeSeconds = 0.14f;

        private CanvasGroup group;
        private float targetAlpha;

        public string PageId => pageId;
        public string Title => title;
        public bool ShowBackButton => showBackButton;
        public bool IsOpen { get; private set; }

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
        }

        public void Configure(string id, string pageTitle, bool backButton)
        {
            pageId = id;
            title = pageTitle;
            showBackButton = backButton;
        }

        public void SetOpen(bool open, bool instant = false)
        {
            if (group == null)
                group = GetComponent<CanvasGroup>();

            IsOpen = open;
            targetAlpha = open ? 1f : 0f;
            group.interactable = open;
            group.blocksRaycasts = open;

            if (instant || fadeSeconds <= 0f)
            {
                group.alpha = targetAlpha;
                gameObject.SetActive(open);
                return;
            }

            if (open)
                gameObject.SetActive(true);
        }

        private void Update()
        {
            if (group == null || Mathf.Approximately(group.alpha, targetAlpha))
            {
                if (!IsOpen && group != null && group.alpha <= 0.001f && gameObject.activeSelf)
                    gameObject.SetActive(false);
                return;
            }

            group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeSeconds));
            if (!IsOpen && group.alpha <= 0.001f)
                gameObject.SetActive(false);
        }
    }
}
