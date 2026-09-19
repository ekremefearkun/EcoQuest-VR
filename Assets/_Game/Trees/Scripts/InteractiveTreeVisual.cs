using UnityEngine;

// Purely visual, self-contained tree state. Registers with the scene's TreeEnvironmentMonitor
// and only updates its own renderers when notified of a stage change - no Update loop,
// no Instantiate/Destroy, and no writes back into any existing gameplay system.
public sealed class InteractiveTreeVisual : MonoBehaviour
{
    [SerializeField] private TreeEnvironmentMonitor monitor;
    [SerializeField] private TreeVisualStageSettings stageSettings;

    [Header("Renderer References (assign in Inspector)")]
    [Tooltip("Renderer showing the tree's leaf canopy. Disabled in the leaf-drop and dried stages.")]
    [SerializeField] private Renderer leafRenderer;
    [Tooltip("Renderer showing the tree's trunk/branches. Material swaps in the dried stage.")]
    [SerializeField] private Renderer trunkRenderer;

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
        if (leafRenderer != null)
        {
            leafRenderer.enabled = leavesVisible;
            if (leavesVisible && stageSettings != null)
            {
                leafRenderer.sharedMaterial = stage == TreeVisualStageSettings.StageHealthy
                    ? stageSettings.HealthyLeafMaterial
                    : stageSettings.YellowingLeafMaterial;
            }
        }

        if (trunkRenderer != null && stageSettings != null)
        {
            trunkRenderer.sharedMaterial = stage == TreeVisualStageSettings.StageDried
                ? stageSettings.DriedTrunkMaterial
                : stageSettings.NormalTrunkMaterial;
        }
    }
}
