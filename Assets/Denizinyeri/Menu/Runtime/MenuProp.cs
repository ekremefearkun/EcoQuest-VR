using UnityEngine;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Menudeki 3B nesnelerin yumusak donme ve suzulme hareketi. Sahne durgun
    /// gorunmesin diye; hiz dusuk tutuldu, VR'da hizli hareket rahatsiz ediyor.
    /// </summary>
    public sealed class MenuProp : MonoBehaviour
    {
        [SerializeField, Tooltip("Saniyedeki donus (derece).")]
        private float degreesPerSecond = 8f;

        [SerializeField, Tooltip("Suzulme genligi (metre).")]
        private float bobHeight = 0.04f;

        [SerializeField, Min(0.1f)] private float bobSeconds = 4.5f;

        [SerializeField, Tooltip("Ayni anda hareket etmesinler diye faz kaydirmasi.")]
        private float phase;

        private Vector3 origin;

        public void Configure(float rotationSpeed, float height, float period, float phaseOffset)
        {
            degreesPerSecond = rotationSpeed;
            bobHeight = height;
            bobSeconds = Mathf.Max(0.1f, period);
            phase = phaseOffset;
        }

        private void Awake()
        {
            origin = transform.localPosition;
        }

        private void Update()
        {
            if (!Mathf.Approximately(degreesPerSecond, 0f))
                transform.Rotate(Vector3.up, degreesPerSecond * Time.deltaTime, Space.Self);

            if (bobHeight > 0f)
            {
                float offset = Mathf.Sin((Time.time / bobSeconds + phase) * Mathf.PI * 2f) * bobHeight;
                transform.localPosition = origin + new Vector3(0f, offset, 0f);
            }
        }
    }
}
