using UnityEngine;

public sealed class ClimateTerrainController : MonoBehaviour
{
    [SerializeField] private Terrain targetTerrain;
    [SerializeField] private TerrainLayer[] climateStages;
    [SerializeField] private float[] stageHeightMultipliers = { 1f, 0.86f, 0.72f, 0.58f };
    [SerializeField, Min(1f)] private float stageDuration = 12f;
    [SerializeField, Min(0.1f)] private float heightTransitionDuration = 10f;
    [SerializeField, Min(0.1f)] private float textureTransitionDuration = 10f;
    [SerializeField] private bool advanceAutomatically = true;
    [SerializeField] private bool loopStages;
    [SerializeField, Min(0)] private int currentStage;

    private float elapsedTime;
    private float baseTerrainHeight;
    private float heightTransitionElapsed;
    private float heightTransitionStart;
    private float targetTerrainHeight;
    private bool isHeightTransitioning;
    private float textureTransitionElapsed;
    private int textureTransitionFromStage;
    private int textureTransitionToStage;
    private bool isTextureTransitioning;
    private float[,,] textureBlendMap;
    private TerrainData runtimeTerrainData;

    public int CurrentStage => currentStage;

    private void Awake()
    {
        if (targetTerrain != null)
        {
            runtimeTerrainData = Instantiate(targetTerrain.terrainData);
            runtimeTerrainData.alphamapResolution = 32;
            runtimeTerrainData.terrainLayers = climateStages;
            targetTerrain.terrainData = runtimeTerrainData;
            baseTerrainHeight = runtimeTerrainData.size.y;

            TerrainCollider terrainCollider = targetTerrain.GetComponent<TerrainCollider>();
            if (terrainCollider != null)
                terrainCollider.terrainData = runtimeTerrainData;
        }

        ApplyStage(currentStage);
    }

    private void OnDestroy()
    {
        if (runtimeTerrainData != null)
            Destroy(runtimeTerrainData);
    }

    private void Update()
    {
        UpdateTerrainHeight();
        UpdateTextureBlend();

        if (!advanceAutomatically || climateStages == null || climateStages.Length < 2)
            return;

        elapsedTime += Time.deltaTime;
        if (elapsedTime < stageDuration)
            return;

        elapsedTime = 0f;
        int nextStage = currentStage + 1;
        if (nextStage >= climateStages.Length)
        {
            if (!loopStages)
            {
                advanceAutomatically = false;
                return;
            }

            nextStage = 0;
        }

        ApplyStage(nextStage);
    }

    [ContextMenu("Next Climate Stage")]
    public void NextStage()
    {
        if (climateStages == null || climateStages.Length == 0)
            return;

        ApplyStage((currentStage + 1) % climateStages.Length);
        elapsedTime = 0f;
    }

    public void ApplyStage(int stageIndex)
    {
        if (targetTerrain == null || climateStages == null || climateStages.Length == 0)
            return;

        int previousStage = currentStage;
        currentStage = Mathf.Clamp(stageIndex, 0, climateStages.Length - 1);
        TerrainLayer layer = climateStages[currentStage];
        if (layer == null)
            return;

        TerrainData terrainData = targetTerrain.terrainData;
        terrainData.terrainLayers = climateStages;
        if (baseTerrainHeight <= 0f)
            baseTerrainHeight = terrainData.size.y;

        float stageHeight = baseTerrainHeight * GetHeightMultiplier(currentStage);
        if (Application.isPlaying)
        {
            BeginHeightTransition(stageHeight);
            BeginTextureTransition(previousStage, currentStage);
        }
        else
        {
            SetTerrainHeight(stageHeight);
            SetTextureBlend(currentStage, currentStage, 1f);
        }
    }

    private void BeginHeightTransition(float targetHeight)
    {
        heightTransitionStart = targetTerrain.terrainData.size.y;
        targetTerrainHeight = targetHeight;
        heightTransitionElapsed = 0f;
        isHeightTransitioning = !Mathf.Approximately(heightTransitionStart, targetTerrainHeight);
    }

    private void UpdateTerrainHeight()
    {
        if (!isHeightTransitioning || targetTerrain == null)
            return;

        heightTransitionElapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(heightTransitionElapsed / heightTransitionDuration);
        float easedProgress = Mathf.SmoothStep(0f, 1f, progress);
        SetTerrainHeight(Mathf.Lerp(heightTransitionStart, targetTerrainHeight, easedProgress));

        if (progress >= 1f)
        {
            isHeightTransitioning = false;
            targetTerrain.Flush();
        }
    }

    private void SetTerrainHeight(float height)
    {
        TerrainData terrainData = targetTerrain.terrainData;
        Vector3 terrainSize = terrainData.size;
        terrainSize.y = height;
        terrainData.size = terrainSize;
    }

    private void BeginTextureTransition(int fromStage, int toStage)
    {
        textureTransitionFromStage = Mathf.Clamp(fromStage, 0, climateStages.Length - 1);
        textureTransitionToStage = Mathf.Clamp(toStage, 0, climateStages.Length - 1);
        textureTransitionElapsed = 0f;
        isTextureTransitioning = textureTransitionFromStage != textureTransitionToStage;

        if (!isTextureTransitioning)
            SetTextureBlend(textureTransitionToStage, textureTransitionToStage, 1f);
    }

    private void UpdateTextureBlend()
    {
        if (!isTextureTransitioning || targetTerrain == null)
            return;

        textureTransitionElapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(textureTransitionElapsed / textureTransitionDuration);
        float easedProgress = Mathf.SmoothStep(0f, 1f, progress);
        SetTextureBlend(textureTransitionFromStage, textureTransitionToStage, easedProgress);

        if (progress >= 1f)
            isTextureTransitioning = false;
    }

    private void SetTextureBlend(int fromStage, int toStage, float progress)
    {
        TerrainData terrainData = targetTerrain.terrainData;
        int resolution = terrainData.alphamapResolution;
        int layerCount = terrainData.terrainLayers.Length;
        if (layerCount == 0)
            return;

        if (textureBlendMap == null ||
            textureBlendMap.GetLength(0) != resolution ||
            textureBlendMap.GetLength(2) != layerCount)
        {
            textureBlendMap = new float[resolution, resolution, layerCount];
        }

        int safeFromStage = Mathf.Clamp(fromStage, 0, layerCount - 1);
        int safeToStage = Mathf.Clamp(toStage, 0, layerCount - 1);
        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                for (int layer = 0; layer < layerCount; layer++)
                    textureBlendMap[y, x, layer] = 0f;

                textureBlendMap[y, x, safeFromStage] = 1f - progress;
                textureBlendMap[y, x, safeToStage] += progress;
            }
        }

        terrainData.SetAlphamaps(0, 0, textureBlendMap);
    }

    private float GetHeightMultiplier(int stageIndex)
    {
        if (stageHeightMultipliers == null || stageIndex >= stageHeightMultipliers.Length)
            return 1f;

        return Mathf.Clamp(stageHeightMultipliers[stageIndex], 0.1f, 1f);
    }

    public void Configure(Terrain terrain, TerrainLayer[] stages)
    {
        targetTerrain = terrain;
        climateStages = stages;
        baseTerrainHeight = terrain != null ? terrain.terrainData.size.y : 0f;
        currentStage = 0;
        ApplyStage(0);
    }
}
