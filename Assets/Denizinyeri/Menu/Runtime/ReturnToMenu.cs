using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Bolumden ana menuye donus. Kumandanin menu tusu ya da klavyede Esc
    /// **basili tutulunca** calisir: tek dokunusla oyundan atilmak, ozellikle
    /// VR'da, en sinir bozucu hatalardan biri.
    ///
    /// Girdi burada kodla tanimlanir; ekibin ortak Input Actions varligina
    /// dokunmamak icin.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ReturnToMenu : MonoBehaviour
    {
        [SerializeField, Tooltip("Menu sahnesinin adi.")]
        private string menuSceneName = "DenizMenu";

        [SerializeField, Min(0.2f), Tooltip("Tusun kac saniye basili tutulmasi gerektigi.")]
        private float holdSeconds = 0.8f;

        private InputAction action;
        private bool loading;

        private void OnEnable()
        {
            action = new InputAction("MenuyeDon", InputActionType.Button, interactions: $"hold(duration={holdSeconds})");
            action.AddBinding("<Keyboard>/escape");
            action.AddBinding("<XRController>{LeftHand}/menuButton");
            action.AddBinding("<XRController>{RightHand}/menuButton");
            action.performed += OnPerformed;
            action.Enable();
        }

        private void OnDisable()
        {
            if (action == null)
                return;

            action.performed -= OnPerformed;
            action.Disable();
            action.Dispose();
            action = null;
        }

        private void OnPerformed(InputAction.CallbackContext context)
        {
            if (loading)
                return;

            if (!MenuSceneLoader.IsSceneInBuild(menuSceneName))
            {
                Debug.LogWarning($"[Denizinyeri] Menü sahnesi build listesinde değil: {menuSceneName}");
                return;
            }

            loading = true;
            SceneManager.LoadSceneAsync(menuSceneName, LoadSceneMode.Single);
        }
    }
}
