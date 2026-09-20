using UnityEngine;

// Purely visual, self-contained tree state. Registers with the scene's TreeEnvironmentMonitor
// and only updates its own renderers when notified of a stage change - no Update loop,
// no Instantiate/Destroy, and no writes back into any existing gameplay system.
public sealed class InteractiveTreeVisual : MonoBehaviour
{
    [SerializeField] private TreeEnvironmentMonitor monitor;
    [SerializeField] private TreeVisualStageSettings stageSettings;

    [Header("Renderer References (assign in Inspector)")]
    [Tooltip("Renderers showing the tree's leaf/canopy clusters. Disabled in the leaf-drop and dried stages.")]
    [SerializeField] private Renderer[] leafRenderers;
    [Tooltip("Renderers showing the tree's trunk and branches. Material swaps in the dried stage.")]
    [SerializeField] private Renderer[] trunkRenderers;

    private int appliedStage = -1;

    private void OnEnable()
    {
        if (monitor == null)
            monitor = FindFirstObjectByType<TreeEnvironmentMonitor>();

        if (monitor != null)
            monitor.Register(this);
    }

    private void OnDisable()
    {
        if (monitor != null)
            monitor.Unregister(this);
    }

    public void ApplyStage(int stage)
    {
        if (stage == appliedStage)
            return;

        appliedStage = stage;

        bool leavesVisible = stage < TreeVisualStageSettings.StageLeafDrop;
        Material leafMaterial = null;
        if (stageSettings != null)
        {
            leafMaterial = stage == TreeVisualStageSettings.StageHealthy
                ? stageSettings.HealthyLeafMaterial
                : stageSettings.YellowingLeafMaterial;
        }

        if (leafRenderers != null)
        {
            for (int i = 0; i < leafRenderers.Length; i++)
            {
                Renderer leafRenderer = leafRenderers[i];
                if (leafRenderer == null)
                    continue;

                leafRenderer.enabled = leavesVisible;
                if (leavesVisible && leafMaterial != null)
                    leafRenderer.sharedMaterial = leafMaterial;
            }
        }

        Material trunkMaterial = null;
        if (stageSettings != null)
        {
            trunkMaterial = stage == TreeVisualStageSettings.StageDried
                ? stageSettings.DriedTrunkMaterial
                : stageSettings.NormalTrunkMaterial;
        }

        if (trunkRenderers != null && trunkMaterial != null)
        {
            for (int i = 0; i < trunkRenderers.Length; i++)
            {
                if (trunkRenderers[i] != null)
                    trunkRenderers[i].sharedMaterial = trunkMaterial;
            }
        }
    }
}
