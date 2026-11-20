using System.Linq;
using UnityEngine;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Main-menu "replay tutorial" action: flags a replay and loads the first playable level,
    /// whose <see cref="TutorialController"/> then starts the tutorial directly.
    /// Wired to the home page button by the editor setup (persistent listener).
    /// </summary>
    public sealed class TutorialMenuEntry : MonoBehaviour
    {
        [SerializeField] private MainMenuController controller;

        public void StartTutorial()
        {
            if (controller == null)
                controller = GetComponentInParent<MainMenuController>();
            if (controller == null || controller.Catalog == null)
                return;

            LevelEntry first = controller.Catalog.Entries.FirstOrDefault(e => e.Playable);
            if (first == null || !MenuSceneLoader.CanLoad(first))
            {
                controller.SetStatus("Alıştırma bölümü build listesinde değil.");
                return;
            }

            TutorialProgress.RequestReplay();
            controller.LoadLevel(first);
        }
    }
}
