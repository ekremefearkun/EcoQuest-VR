using System.Collections.Generic;
using UnityEngine;

namespace Denizinyeri.Recycling
{
    /// <summary>
    /// Haritaya konan cop dogma noktasi. Varsayilan olarak her turden atik dogar;
    /// "Sadece secili turler" acilirsa yalnizca isaretlenen kategoriler dogar —
    /// ornegin masanin ustune sadece kagit, lavabonun yanina sadece organik.
    ///
    /// Sahne penceresinde kategori renginde bir kure olarak gorunur.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WasteSpawnPoint : MonoBehaviour
    {
        [SerializeField, Tooltip("Kapali ise yalnizca asagida isaretli kategoriler bu noktada dogar.")]
        private bool allowAnyCategory = true;

        [SerializeField, Tooltip("Bu noktada dogabilecek kategoriler.")]
        private List<WasteCategory> allowedCategories = new();

        [SerializeField, Min(0f), Tooltip("Nokta etrafinda yatayda rastgele kayma (metre).")]
        private float scatterRadius = 0.12f;

        [SerializeField, Tooltip("Atik rastgele yone bakarak dogsun.")]
        private bool randomYaw = true;

        [SerializeField, Tooltip("Kapali ise tur basinda bu noktada atik dogmaz.")]
        private bool active = true;

        public bool IsActive => active && isActiveAndEnabled;
        public bool AllowAnyCategory => allowAnyCategory;
        public IReadOnlyList<WasteCategory> AllowedCategories => allowedCategories;

        public bool Accepts(WasteCategory category)
        {
            return allowAnyCategory || allowedCategories.Contains(category);
        }

        /// <summary>Bu noktada dogacak atigin konumu ve donusu.</summary>
        public void GetSpawnPose(System.Random random, out Vector3 position, out Quaternion rotation)
        {
            Vector2 offset = Vector2.zero;
            if (scatterRadius > 0f)
            {
                double angle = random.NextDouble() * Mathf.PI * 2.0;
                double distance = random.NextDouble() * scatterRadius;
                offset = new Vector2((float)(System.Math.Cos(angle) * distance), (float)(System.Math.Sin(angle) * distance));
            }

            position = transform.position + new Vector3(offset.x, 0f, offset.y);
            rotation = randomYaw
                ? Quaternion.Euler(0f, (float)(random.NextDouble() * 360.0), 0f)
                : transform.rotation;
        }

        /// <summary>Bu noktanin izin verdigi kategorilerle verilen kumeyi kesistirir.</summary>
        public void FilterCategories(HashSet<WasteCategory> categories, HashSet<WasteCategory> result)
        {
            result.Clear();
            foreach (WasteCategory category in categories)
            {
                if (Accepts(category))
                    result.Add(category);
            }
        }

        private void OnDrawGizmos()
        {
            Color color = allowAnyCategory || allowedCategories.Count == 0
                ? new Color(0.85f, 0.85f, 0.85f)
                : allowedCategories[0].ToDisplayColor();

            Gizmos.color = active ? color : color * 0.35f;
            Gizmos.DrawWireSphere(transform.position, Mathf.Max(0.06f, scatterRadius));
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 0.18f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 1f, 1f, 0.25f);
            Gizmos.DrawSphere(transform.position, Mathf.Max(0.06f, scatterRadius));
        }
    }
}
