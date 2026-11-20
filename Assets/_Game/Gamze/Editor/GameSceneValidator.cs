using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Denizinyeri.Menu;
using Denizinyeri.Recycling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>
/// Static checks for the playable recycling scenes in Build Settings. Catches the
/// configuration mistakes that silently break XR trash collection:
///  - teleport areas on an interaction layer the grab (Near-Far) interactor also uses,
///    which lets the floor steal the grab ray;
///  - waste colliders much smaller than their visible mesh (rays cannot hit them);
///  - waste categories without a matching recycle bin (round can never complete);
///  - world-space UI without an EventSystem / XR UI input module;
///  - missing scripts and invalid level-flow targets.
/// Run from Tools > RecycleGame > Validate Game Scenes, or in batch mode with
/// -executeMethod GameSceneValidator.ValidateBatch
/// </summary>
public static class GameSceneValidator
{
    private const float MinimumColliderCoverage = 0.5f;
    private const float MinimumRayCoverage = 0.5f;

    [MenuItem("Tools/RecycleGame/Validate Game Scenes")]
    public static void ValidateFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        string activeScene = SceneManager.GetActiveScene().path;
        int errors = ValidateAll(out string report);
        Debug.Log(report);
        if (errors > 0)
            Debug.LogError($"[GameSceneValidator] {errors} problem(s) found. See the report above.");

        if (!string.IsNullOrEmpty(activeScene))
            EditorSceneManager.OpenScene(activeScene, OpenSceneMode.Single);
    }

    public static void ValidateBatch()
    {
        int errors = ValidateAll(out string report);
        Debug.Log(report);
        EditorApplication.Exit(errors > 0 ? 1 : 0);
    }

    public static int ValidateAll(out string report)
    {
        var builder = new StringBuilder("[GameSceneValidator] Build scene report\n");
        int errors = 0;
        foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
        {
            if (!buildScene.enabled || !File.Exists(buildScene.path))
                continue;

            Scene scene = EditorSceneManager.OpenScene(buildScene.path, OpenSceneMode.Single);
            builder.AppendLine($"== {scene.name}");
            errors += ValidateScene(scene, builder);
        }

        builder.AppendLine(errors == 0 ? "RESULT: OK" : $"RESULT: {errors} error(s)");
        report = builder.ToString();
        return errors;
    }

    private static int ValidateScene(Scene scene, StringBuilder log)
    {
        int errors = 0;
        GameObject[] roots = scene.GetRootGameObjects();

        int missingScripts = roots
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
        if (missingScripts > 0)
            errors += Error(log, $"{missingScripts} missing script component(s).");

        T[] All<T>() where T : Component =>
            roots.SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        // UI: world-space raycasters need an EventSystem with the XR UI module.
        if (All<TrackedDeviceGraphicRaycaster>().Length > 0)
        {
            if (All<EventSystem>().Length == 0)
                errors += Error(log, "TrackedDeviceGraphicRaycaster present but no EventSystem: XR UI cannot be clicked.");
            else if (All<XRUIInputModule>().Length == 0)
                errors += Error(log, "EventSystem present but no XRUIInputModule: XR rays cannot press UI.");
        }

        // Teleport areas must not share an interaction layer with grab interactors.
        NearFarInteractor[] grabInteractors = All<NearFarInteractor>();
        int grabLayers = grabInteractors.Aggregate(0, (mask, i) => mask | i.interactionLayers.value);
        foreach (BaseTeleportationInteractable teleport in All<BaseTeleportationInteractable>())
        {
            if ((teleport.interactionLayers.value & grabLayers) != 0)
                errors += Error(log, $"Teleport interactable '{Path(teleport.transform)}' shares an interaction layer with the Near-Far grab interactor; the floor will steal the grab ray.");
        }

        WasteItem[] wasteItems = All<WasteItem>();
        if (wasteItems.Length == 0)
        {
            log.AppendLine("   (no recycling gameplay)");
            return errors;
        }

        // Every waste category needs an active bin, otherwise the round never completes.
        var binCategories = new HashSet<WasteCategory>(
            All<RecycleBin>().Where(b => b.isActiveAndEnabled || b.gameObject.activeInHierarchy).Select(b => b.AcceptedCategory));
        foreach (WasteCategory category in wasteItems.Select(w => w.Category).Distinct())
        {
            if (!binCategories.Contains(category))
                errors += Error(log, $"Waste category {category} has no active RecycleBin: the round can never be completed.");
        }

        Physics.SyncTransforms();
        foreach (WasteItem item in wasteItems)
        {
            string itemPath = Path(item.transform);
            if (item.GetComponent<XRGrabInteractable>() == null)
                errors += Error(log, $"'{itemPath}' has no XRGrabInteractable.");
            if (item.GetComponent<Rigidbody>() == null)
                errors += Error(log, $"'{itemPath}' has no Rigidbody.");

            Collider[] colliders = item.GetComponentsInChildren<Collider>(true).Where(c => !c.isTrigger).ToArray();
            if (colliders.Length == 0)
            {
                errors += Error(log, $"'{itemPath}' has no solid collider: XR rays cannot hit it.");
                continue;
            }

            if (item.TryGetComponent(out BoxCollider box) && TryGetLocalRendererBounds(item.transform, out Bounds visual))
            {
                Vector3 mesh = visual.size;
                float largest = Mathf.Max(mesh.x, Mathf.Max(mesh.y, mesh.z));
                float minRatio = float.MaxValue;
                float maxRatio = 0f;
                for (int axis = 0; axis < 3; axis++)
                {
                    if (mesh[axis] < largest * 0.05f)
                        continue; // flat axis (e.g. paper sheet): ratio is meaningless
                    float r = box.size[axis] / mesh[axis];
                    minRatio = Mathf.Min(minRatio, r);
                    maxRatio = Mathf.Max(maxRatio, r);
                }

                log.AppendLine($"   info: {item.name} collider/visual ratio {minRatio:0.00}..{maxRatio:0.00}");
                if (box.size.x < mesh.x * MinimumColliderCoverage &&
                    box.size.y < mesh.y * MinimumColliderCoverage &&
                    box.size.z < mesh.z * MinimumColliderCoverage)
                {
                    errors += Error(log, $"'{itemPath}' BoxCollider {box.size} is far smaller than its visual {mesh}.");
                }
                else if (minRatio > 3f)
                {
                    Warn(log, $"'{itemPath}' BoxCollider {box.size.ToString("F4")} is much larger than its visual {mesh.ToString("F4")} centered {visual.center.ToString("F5")} (invisible grab volume).");
                }
            }

            float coverage = MeasureTopDownRayCoverage(item, colliders);
            if (coverage < MinimumRayCoverage)
                errors += Error(log, $"'{itemPath}' colliders cover only {coverage:P0} of its visible footprint; rays aimed at the visible object miss it.");
        }

        foreach (LevelFlowControllerProbe flow in LevelFlowControllerProbe.Find(roots))
        {
            if (!string.IsNullOrEmpty(flow.NextScene) && !MenuSceneLoader.IsSceneInBuild(flow.NextScene))
                errors += Error(log, $"LevelFlowController next scene '{flow.NextScene}' is not in Build Settings.");
        }

        if (All<LevelResultReporter>().Length == 0)
            Warn(log, "No LevelResultReporter: menu progress/stars are not saved for this level.");
        if (All<XrComfortApplier>().Length == 0)
            Warn(log, "No XrComfortApplier: menu comfort settings are not applied in this level.");

        log.AppendLine($"   waste items: {wasteItems.Length}, bins: {binCategories.Count} categories, grab interactors: {grabInteractors.Length}");
        return errors;
    }

    /// <summary>
    /// Casts a 5x5 grid of downward rays over the item's renderer footprint, the way a
    /// controller ray pointing at the visible object would, and returns the fraction that
    /// hit one of the item's own colliders. Only the item's colliders are tested, so the
    /// result does not depend on where the item was authored (spawners move items at runtime).
    /// </summary>
    private static float MeasureTopDownRayCoverage(WasteItem item, Collider[] itemColliders)
    {
        Renderer[] renderers = item.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return 1f;

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers)
            bounds.Encapsulate(r.bounds);

        const int grid = 5;
        int hits = 0;
        int total = 0;
        for (int x = 0; x < grid; x++)
        {
            for (int z = 0; z < grid; z++)
            {
                // Stay within the inner 60% of the footprint so we test the visible body, not empty corners.
                float u = Mathf.Lerp(-0.6f, 0.6f, x / (grid - 1f));
                float v = Mathf.Lerp(-0.6f, 0.6f, z / (grid - 1f));
                Vector3 origin = new(
                    bounds.center.x + bounds.extents.x * u,
                    bounds.max.y + 0.5f,
                    bounds.center.z + bounds.extents.z * v);

                total++;
                var ray = new Ray(origin, Vector3.down);
                float distance = bounds.size.y + 1f;
                if (itemColliders.Any(c => c.enabled && c.Raycast(ray, out _, distance)))
                    hits++;
            }
        }

        return total == 0 ? 1f : hits / (float)total;
    }

    /// <summary>All renderers of the item, expressed in the item's local space.</summary>
    private static bool TryGetLocalRendererBounds(Transform root, out Bounds bounds)
    {
        bounds = default;
        bool any = false;
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            Bounds local = renderer.localBounds;
            Vector3 min = local.min;
            Vector3 max = local.max;
            for (int corner = 0; corner < 8; corner++)
            {
                var point = new Vector3(
                    (corner & 1) == 0 ? min.x : max.x,
                    (corner & 2) == 0 ? min.y : max.y,
                    (corner & 4) == 0 ? min.z : max.z);
                Vector3 inRoot = root.InverseTransformPoint(renderer.transform.TransformPoint(point));
                if (!any)
                {
                    bounds = new Bounds(inRoot, Vector3.zero);
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(inRoot);
                }
            }
        }

        return any;
    }

    private static int Error(StringBuilder log, string message)
    {
        log.AppendLine("   ERROR: " + message);
        return 1;
    }

    private static void Warn(StringBuilder log, string message)
    {
        log.AppendLine("   warning: " + message);
    }

    private static string Path(Transform transform)
    {
        var parts = new List<string>();
        for (Transform t = transform; t != null; t = t.parent)
            parts.Insert(0, t.name);
        return string.Join("/", parts);
    }

    /// <summary>Reads LevelFlowController.nextSceneName without making the field public.</summary>
    private readonly struct LevelFlowControllerProbe
    {
        public LevelFlowControllerProbe(string nextScene) => NextScene = nextScene;

        public string NextScene { get; }

        public static IEnumerable<LevelFlowControllerProbe> Find(GameObject[] roots)
        {
            foreach (LevelFlowController controller in roots.SelectMany(r => r.GetComponentsInChildren<LevelFlowController>(true)))
            {
                SerializedProperty property = new SerializedObject(controller).FindProperty("nextSceneName");
                yield return new LevelFlowControllerProbe(property != null ? property.stringValue : string.Empty);
            }
        }
    }
}
