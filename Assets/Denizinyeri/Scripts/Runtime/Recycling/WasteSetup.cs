using System.Text;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Denizinyeri.Recycling
{
    /// <summary>
    /// Herhangi bir modeli tutulabilir bir atiga cevirir. Hem spawner (calisma
    /// zamani) hem de etiketleme araci (editor) buradan gecer; kurulum tek yerde.
    /// </summary>
    public static class WasteSetup
    {
        /// <summary>Kategoriye gore makul varsayilan kutle (kg).</summary>
        public static float DefaultMass(WasteCategory category)
        {
            return category switch
            {
                WasteCategory.Paper => 0.08f,
                WasteCategory.Plastic => 0.12f,
                WasteCategory.Glass => 0.28f,
                WasteCategory.Metal => 0.18f,
                WasteCategory.Organic => 0.15f,
                WasteCategory.Household => 0.14f,
                _ => 0.15f
            };
        }

        /// <summary>
        /// Collider, Rigidbody, XRGrabInteractable ve WasteItem'i kurar. Var olan
        /// bilesenlere dokunmaz, yalnizca eksigi tamamlar ve ayarlarini duzeltir.
        /// </summary>
        public static WasteItem Apply(GameObject target, WasteCategory category, string displayName, float mass)
        {
            if (target == null)
                return null;

            EnsureCollider(target);

            Rigidbody body = GetOrAdd<Rigidbody>(target);
            body.mass = Mathf.Max(0.01f, mass);
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.maxLinearVelocity = 8f;
            body.maxAngularVelocity = 16f;
            body.solverIterations = 12;
            body.solverVelocityIterations = 4;
            body.isKinematic = false;

            XRGrabInteractable grab = GetOrAdd<XRGrabInteractable>(target);
            grab.throwOnDetach = true;
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.velocityDamping = 1f;
            grab.velocityScale = 1f;
            grab.angularVelocityDamping = 1f;
            grab.angularVelocityScale = 1f;
            grab.useDynamicAttach = true;

            WasteItem item = GetOrAdd<WasteItem>(target);
            item.Configure(category, string.IsNullOrWhiteSpace(displayName) ? SuggestDisplayName(target, category) : displayName);

            return item;
        }

        /// <summary>Nesne adindan okunabilir ad turetir: "P_Cop_MuzKabugu" -> "Muz Kabugu".</summary>
        public static string SuggestDisplayName(GameObject target, WasteCategory category)
        {
            if (target == null)
                return category.ToTurkishName() + " atığı";

            string name = target.name.Replace("(Clone)", string.Empty).Trim();
            foreach (string prefix in new[] { "P_", "Cop_", "Waste_", "M_" })
            {
                if (name.StartsWith(prefix, System.StringComparison.Ordinal))
                    name = name.Substring(prefix.Length);
            }

            var builder = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (i > 0 && char.IsUpper(c) && !char.IsUpper(name[i - 1]))
                    builder.Append(' ');
                builder.Append(c);
            }

            string cleaned = builder.ToString().Replace('_', ' ').Trim();
            return string.IsNullOrEmpty(cleaned) ? category.ToTurkishName() + " atığı" : cleaned;
        }

        private static void EnsureCollider(GameObject target)
        {
            Collider[] colliders = target.GetComponentsInChildren<Collider>(true);

            if (colliders.Length == 0)
            {
                Bounds bounds = CalculateLocalRendererBounds(target);
                BoxCollider box = target.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = new Vector3(
                    Mathf.Max(0.04f, bounds.size.x),
                    Mathf.Max(0.04f, bounds.size.y),
                    Mathf.Max(0.04f, bounds.size.z));
                return;
            }

            // Konkav MeshCollider dinamik Rigidbody ile calismaz.
            foreach (Collider collider in colliders)
            {
                if (collider is MeshCollider { convex: false } meshCollider)
                    meshCollider.convex = true;
            }
        }

        private static Bounds CalculateLocalRendererBounds(GameObject target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return new Bounds(Vector3.zero, Vector3.one * 0.1f);

            Bounds worldBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                worldBounds.Encapsulate(renderers[i].bounds);

            // InverseTransformVector can produce negative components for rotated
            // targets; collider sizes must be positive.
            Vector3 localSize = target.transform.InverseTransformVector(worldBounds.size);
            return new Bounds(
                target.transform.InverseTransformPoint(worldBounds.center),
                new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z)));
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }
    }
}
