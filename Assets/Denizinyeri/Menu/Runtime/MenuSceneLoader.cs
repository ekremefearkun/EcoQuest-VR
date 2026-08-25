using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Bolum yuklemesi: once kararma, sonra arka planda yukleme, yukleme bitince
    /// sahne degisimi. Sahne Build Settings listesinde degilse yukleme denenmez,
    /// bunun yerine ekranda neyin eksik oldugu yazilir.
    /// </summary>
    public sealed class MenuSceneLoader : MonoBehaviour
    {
        [SerializeField] private ScreenFader fader;
        [SerializeField] private TMP_Text statusText;

        private bool loading;

        public bool IsLoading => loading;

        public void Configure(ScreenFader screenFader, TMP_Text status)
        {
            fader = screenFader;
            statusText = status;
        }

        /// <summary>Sahne oyun icinde yuklenebilir mi (build listesinde mi).</summary>
        public static bool CanLoad(LevelEntry entry)
        {
            return entry != null && IsSceneInBuild(entry.SceneName);
        }

        /// <summary>
        /// Build listesini dogrudan tarar. Application.CanStreamedLevelBeLoaded
        /// yalnizca oyun calisirken dogru cevap veriyor; bu yol editorde de,
        /// derlenmis oyunda da ayni sonucu verir.
        /// </summary>
        public static bool IsSceneInBuild(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return false;

            int count = SceneManager.sceneCountInBuildSettings;
            for (int index = 0; index < count; index++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(index);
                if (string.Equals(Path.GetFileNameWithoutExtension(path), sceneName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        public void Load(LevelEntry entry)
        {
            if (loading || entry == null)
                return;

            if (!CanLoad(entry))
            {
                ShowStatus($"“{entry.Title}” sahnesi Build Settings listesinde değil. Menü klasöründeki OKUBENI dosyasına bak.");
                Debug.LogWarning($"[Denizinyeri] Sahne build listesinde yok: {entry.SceneName}");
                return;
            }

            MenuProgress.SetLastPlayed(entry.Id);
            LevelResultReporter.PendingLevelId = entry.Id;
            StartCoroutine(LoadRoutine(entry));
        }

        private IEnumerator LoadRoutine(LevelEntry entry)
        {
            loading = true;
            ShowStatus($"{entry.Title} yükleniyor…");

            if (fader != null)
                yield return fader.FadeOut();

            AsyncOperation operation = SceneManager.LoadSceneAsync(entry.SceneName, LoadSceneMode.Single);
            if (operation == null)
            {
                loading = false;
                ShowStatus("Sahne yüklenemedi.");
                if (fader != null)
                    yield return fader.FadeIn();
                yield break;
            }

            operation.allowSceneActivation = false;
            while (operation.progress < 0.9f)
            {
                ShowStatus($"{entry.Title} yükleniyor…  %{Mathf.RoundToInt(operation.progress / 0.9f * 100f)}");
                yield return null;
            }

            operation.allowSceneActivation = true;
        }

        private void ShowStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
        }
    }
}
