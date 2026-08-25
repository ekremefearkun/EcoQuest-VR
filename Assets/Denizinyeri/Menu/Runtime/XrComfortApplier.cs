using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Menudeki konfor ayarlarini sahnedeki XR rig'e uygular: hareket bicimi,
    /// donus bicimi ve acisi, tunel karartmasi, boy duzeltmesi ve el tercihi.
    /// Menuye ve oyun sahnelerine ayni sekilde konur; ayar degistigi anda calisir.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class XrComfortApplier : MonoBehaviour
    {
        [SerializeField, Tooltip("Bos birakilirsa sahnedeki XR Origin bulunur.")]
        private XROrigin origin;

        private float baseCameraOffset;
        private bool captured;

        private void Awake()
        {
            if (origin == null)
                origin = FindFirstObjectByType<XROrigin>(FindObjectsInactive.Include);

            if (origin != null && !captured)
            {
                baseCameraOffset = origin.CameraYOffset;
                captured = true;
            }
        }

        private void OnEnable()
        {
            MenuSettings.Changed += Apply;
            Apply();
        }

        private void OnDisable()
        {
            MenuSettings.Changed -= Apply;
        }

        public void Apply()
        {
            ApplyLocomotion();
            ApplyTurning();
            ApplyVignette();
            ApplyHeight();
        }

        private void ApplyLocomotion()
        {
            MoveStyle move = MenuSettings.Move;
            bool walk = move != MoveStyle.TeleportOnly;
            bool teleport = move != MoveStyle.WalkOnly;

            foreach (ContinuousMoveProvider provider in FindObjectsByType<ContinuousMoveProvider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                provider.enabled = walk;
                SetHandInput(provider.leftHandMoveInput, provider.rightHandMoveInput, MenuSettings.Hand == HandPreference.Right);
            }

            foreach (TeleportationProvider provider in FindObjectsByType<TeleportationProvider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                provider.enabled = teleport;
        }

        private void ApplyTurning()
        {
            bool snap = MenuSettings.Turn == TurnStyle.Snap;

            foreach (SnapTurnProvider provider in FindObjectsByType<SnapTurnProvider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                provider.enabled = snap;
                provider.turnAmount = MenuSettings.SnapTurnDegrees;
                SetHandInput(provider.leftHandTurnInput, provider.rightHandTurnInput, MenuSettings.Hand == HandPreference.Left);
            }

            foreach (ContinuousTurnProvider provider in FindObjectsByType<ContinuousTurnProvider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                provider.enabled = !snap;
                SetHandInput(provider.leftHandTurnInput, provider.rightHandTurnInput, MenuSettings.Hand == HandPreference.Left);
            }
        }

        private void ApplyVignette()
        {
            float aperture = MenuSettings.Vignette switch
            {
                ComfortVignette.Off => 1f,
                ComfortVignette.Strong => 0.55f,
                _ => 0.75f
            };

            foreach (TunnelingVignetteController controller in FindObjectsByType<TunnelingVignetteController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                controller.enabled = MenuSettings.Vignette != ComfortVignette.Off;
                if (controller.defaultParameters != null)
                    controller.defaultParameters.apertureSize = aperture;
            }
        }

        private void ApplyHeight()
        {
            if (origin == null)
                return;

            if (!captured)
            {
                baseCameraOffset = origin.CameraYOffset;
                captured = true;
            }

            origin.CameraYOffset = baseCameraOffset + MenuSettings.HeightOffset;
        }

        /// <summary>
        /// Bir islevi tek ele baglar: kullanilmayan taraf Unused yapilir, boylece
        /// iki cubuk ayni anda hem yurutmez hem dondurmez.
        /// </summary>
        private static void SetHandInput(XRInputValueReader<Vector2> left, XRInputValueReader<Vector2> right, bool useLeft)
        {
            if (left != null)
                left.inputSourceMode = useLeft ? XRInputValueReader.InputSourceMode.InputActionReference : XRInputValueReader.InputSourceMode.Unused;
            if (right != null)
                right.inputSourceMode = useLeft ? XRInputValueReader.InputSourceMode.Unused : XRInputValueReader.InputSourceMode.InputActionReference;
        }
    }
}
