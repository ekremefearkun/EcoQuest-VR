using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public enum RecyclingCategory
{
    Paper,
    Plastic,
    Glass,
    Metal
}

public sealed class RecyclingEnvironmentBridge : MonoBehaviour
{
    [SerializeField] private EnvironmentHealthController environmentHealth;
    [SerializeField, Min(0.1f)] private float scanInterval = 3f;
    [SerializeField, Min(0f)] private float settleDuration = 0.2f;
    [SerializeField, Min(0f)] private float maximumAcceptedVelocity = 1.5f;

    private readonly HashSet<RecyclingItemRuntime> trackedItems = new();
    private float nextScanTime;

    private void Start()
    {
        if (environmentHealth == null)
            environmentHealth = GetComponent<EnvironmentHealthController>();

        ScanScene();
    }

    private void Update()
    {
        if (Time.time >= nextScanTime)
            ScanScene();

        trackedItems.RemoveWhere(item => item == null);
        int unresolvedCount = 0;
        foreach (RecyclingItemRuntime item in trackedItems)
        {
            if (!item.IsProcessed)
                unresolvedCount++;
        }

        environmentHealth?.SetUnsortedTrashCount(unresolvedCount);
    }

    public void ProcessItem(RecyclingItemRuntime item, RecyclingCategory binCategory)
    {
        if (item == null || item.IsProcessed || item.IsResetting)
            return;

        if (item.Category == binCategory)
        {
            item.Accept();
            environmentHealth?.RegisterCorrectSort();
        }
        else
        {
            item.Reject();
            environmentHealth?.RegisterWrongSort();
        }
    }

    private void ScanScene()
    {
        nextScanTime = Time.time + scanInterval;
        Transform[] sceneTransforms = FindObjectsByType<Transform>(
            FindObjectsInactive.Exclude,
            FindObjectsSortMode.None);

        foreach (Transform sceneTransform in sceneTransforms)
        {
            if (TryGetTrashCategory(sceneTransform.name, out RecyclingCategory trashCategory))
            {
                if (HasTrashParent(sceneTransform))
                    continue;

                RegisterTrash(sceneTransform.gameObject, trashCategory);
            }
            else if (TryGetBinCategory(sceneTransform.name, out RecyclingCategory binCategory))
                RegisterBin(sceneTransform.gameObject, binCategory);
        }
    }

    private void RegisterTrash(GameObject trashObject, RecyclingCategory category)
    {
        RecyclingItemRuntime item = trashObject.GetComponent<RecyclingItemRuntime>();
        if (item == null)
            item = trashObject.AddComponent<RecyclingItemRuntime>();

        item.Initialize(this, category);
        trackedItems.Add(item);
    }

    private void RegisterBin(GameObject binObject, RecyclingCategory category)
    {
        if (binObject.GetComponentInChildren<RecyclingBinRuntime>(true) != null)
            return;

        Renderer renderer = binObject.GetComponentInChildren<Renderer>();
        if (renderer == null)
            return;

        Bounds bounds = renderer.bounds;
        GameObject triggerObject = new($"EnvironmentRecycleTrigger_{category}");
        triggerObject.transform.SetParent(binObject.transform, true);
        triggerObject.transform.position = bounds.center + Vector3.up * bounds.extents.y * 0.65f;
        triggerObject.transform.rotation = binObject.transform.rotation;

        Vector3 lossyScale = triggerObject.transform.lossyScale;
        BoxCollider trigger = triggerObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(
            bounds.size.x * 0.8f / Mathf.Max(0.001f, Mathf.Abs(lossyScale.x)),
            Mathf.Max(0.25f, bounds.size.y * 0.45f) / Mathf.Max(0.001f, Mathf.Abs(lossyScale.y)),
            bounds.size.z * 0.8f / Mathf.Max(0.001f, Mathf.Abs(lossyScale.z)));

        RecyclingBinRuntime bin = triggerObject.AddComponent<RecyclingBinRuntime>();
        bin.Initialize(this, category, settleDuration, maximumAcceptedVelocity);
    }

    private static bool TryGetTrashCategory(string objectName, out RecyclingCategory category)
    {
        string normalizedName = NormalizeName(objectName);
        if (normalizedName.Contains("Cop_Kagit") || normalizedName.Contains("Cop_Karton"))
        {
            category = RecyclingCategory.Paper;
            return true;
        }
        if (normalizedName.Contains("Cop_Sise") || normalizedName.Contains("Meshy_PetSise"))
        {
            category = RecyclingCategory.Plastic;
            return true;
        }
        if (normalizedName.Contains("Cop_Teneke"))
        {
            category = RecyclingCategory.Metal;
            return true;
        }

        category = default;
        return false;
    }

    private static bool TryGetBinCategory(string objectName, out RecyclingCategory category)
    {
        string normalizedName = NormalizeName(objectName);
        if (normalizedName.Contains("Kutu_Kagit"))
            category = RecyclingCategory.Paper;
        else if (normalizedName.Contains("Kutu_Plastik"))
            category = RecyclingCategory.Plastic;
        else if (normalizedName.Contains("Kutu_Cam"))
            category = RecyclingCategory.Glass;
        else if (normalizedName.Contains("Kutu_Metal"))
            category = RecyclingCategory.Metal;
        else
        {
            category = default;
            return false;
        }

        return true;
    }

    private static string NormalizeName(string objectName)
    {
        return objectName.Replace("(Clone)", string.Empty).Trim();
    }

    private static bool HasTrashParent(Transform candidate)
    {
        Transform parent = candidate.parent;
        while (parent != null)
        {
            if (TryGetTrashCategory(parent.name, out _))
                return true;

            parent = parent.parent;
        }

        return false;
    }
}

public sealed class RecyclingItemRuntime : MonoBehaviour
{
    private const string GrabInteractableTypeName =
        "UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable";

    private static Type cachedGrabInteractableType;
    private RecyclingEnvironmentBridge bridge;
    private Rigidbody itemRigidbody;
    private Component grabInteractable;
    private PropertyInfo isSelectedProperty;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private Transform spawnParent;
    private Collider[] itemColliders;
    private bool[] colliderEnabledStates;
    private bool grabWasEnabled;
    private bool initialized;

    public RecyclingCategory Category { get; private set; }
    public bool IsProcessed { get; private set; }
    public bool IsResetting { get; private set; }
    public Rigidbody Rigidbody => itemRigidbody;

    public bool IsSelected
    {
        get
        {
            return grabInteractable != null &&
                   isSelectedProperty != null &&
                   isSelectedProperty.GetValue(grabInteractable) is true;
        }
    }

    public void Initialize(RecyclingEnvironmentBridge owner, RecyclingCategory category)
    {
        bridge = owner;
        Category = category;
        if (initialized)
            return;

        initialized = true;
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
        spawnParent = transform.parent;

        foreach (MeshCollider meshCollider in GetComponentsInChildren<MeshCollider>())
            meshCollider.convex = true;

        itemRigidbody = GetComponent<Rigidbody>();
        if (itemRigidbody == null)
            itemRigidbody = gameObject.AddComponent<Rigidbody>();
        itemRigidbody.mass = Mathf.Max(0.1f, itemRigidbody.mass);

        foreach (Component component in GetComponentsInChildren<Component>())
        {
            PropertyInfo property = component.GetType().GetProperty("isSelected", BindingFlags.Instance | BindingFlags.Public);
            if (property == null || property.PropertyType != typeof(bool))
                continue;

            grabInteractable = component;
            isSelectedProperty = property;
            break;
        }

        if (grabInteractable == null)
        {
            Type grabType = FindGrabInteractableType();
            if (grabType != null)
            {
                grabInteractable = gameObject.AddComponent(grabType);
                isSelectedProperty = grabType.GetProperty("isSelected", BindingFlags.Instance | BindingFlags.Public);
            }
        }

        itemColliders = GetComponentsInChildren<Collider>(true);
        colliderEnabledStates = new bool[itemColliders.Length];
        for (int i = 0; i < itemColliders.Length; i++)
            colliderEnabledStates[i] = itemColliders[i] != null && itemColliders[i].enabled;

        grabWasEnabled = grabInteractable is not Behaviour grabBehaviour || grabBehaviour.enabled;
    }

    public void Accept()
    {
        IsProcessed = true;
        itemRigidbody.linearVelocity = Vector3.zero;
        itemRigidbody.angularVelocity = Vector3.zero;
        gameObject.SetActive(false);
    }

    public void Reject()
    {
        if (!IsResetting)
            StartCoroutine(ResetAfterWrongBin());
    }

    private IEnumerator ResetAfterWrongBin()
    {
        IsResetting = true;
        while (IsSelected)
            yield return null;

        yield return new WaitForSeconds(0.35f);
        transform.SetParent(spawnParent, true);
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        RestoreInteraction();
        itemRigidbody.linearVelocity = Vector3.zero;
        itemRigidbody.angularVelocity = Vector3.zero;
        itemRigidbody.WakeUp();
        IsResetting = false;
    }

    private void RestoreInteraction()
    {
        IsProcessed = false;

        if (grabWasEnabled && grabInteractable is Behaviour grabBehaviour)
            grabBehaviour.enabled = true;

        if (itemRigidbody != null)
        {
            itemRigidbody.isKinematic = false;
            itemRigidbody.detectCollisions = true;
        }

        if (itemColliders == null)
            return;

        for (int i = 0; i < itemColliders.Length; i++)
        {
            if (itemColliders[i] != null)
                itemColliders[i].enabled = colliderEnabledStates == null || i >= colliderEnabledStates.Length || colliderEnabledStates[i];
        }
    }

    private static Type FindGrabInteractableType()
    {
        if (cachedGrabInteractableType != null)
            return cachedGrabInteractableType;

        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type grabType = assembly.GetType(GrabInteractableTypeName);
            if (grabType == null)
                continue;

            cachedGrabInteractableType = grabType;
            return cachedGrabInteractableType;
        }

        return null;
    }
}

public sealed class RecyclingBinRuntime : MonoBehaviour
{
    private readonly Dictionary<int, float> enteredTimes = new();
    private readonly Dictionary<int, HashSet<int>> overlappingColliders = new();
    private RecyclingEnvironmentBridge bridge;
    private RecyclingCategory category;
    private float settleDuration;
    private float maximumAcceptedVelocity;

    public void Initialize(
        RecyclingEnvironmentBridge owner,
        RecyclingCategory binCategory,
        float requiredSettleDuration,
        float acceptedVelocity)
    {
        bridge = owner;
        category = binCategory;
        settleDuration = requiredSettleDuration;
        maximumAcceptedVelocity = acceptedVelocity;
    }

    private void OnTriggerEnter(Collider other)
    {
        RecyclingItemRuntime item = other.GetComponentInParent<RecyclingItemRuntime>();
        if (item == null)
            return;

        int itemId = item.GetInstanceID();
        if (!overlappingColliders.TryGetValue(itemId, out HashSet<int> colliders))
        {
            colliders = new HashSet<int>();
            overlappingColliders[itemId] = colliders;
            enteredTimes[itemId] = Time.time;
        }

        colliders.Add(other.GetInstanceID());
    }

    private void OnTriggerStay(Collider other)
    {
        RecyclingItemRuntime item = other.GetComponentInParent<RecyclingItemRuntime>();
        if (item == null || item.IsProcessed || item.IsResetting)
            return;

        int itemId = item.GetInstanceID();
        if (!enteredTimes.TryGetValue(itemId, out float enteredTime))
        {
            enteredTimes[itemId] = Time.time;
            return;
        }

        if (item.IsSelected)
        {
            enteredTimes[itemId] = Time.time;
            return;
        }

        Rigidbody itemRigidbody = item.Rigidbody;
        if (itemRigidbody != null && itemRigidbody.linearVelocity.sqrMagnitude > maximumAcceptedVelocity * maximumAcceptedVelocity)
            return;
        if (Time.time - enteredTime < settleDuration)
            return;

        enteredTimes.Remove(itemId);
        overlappingColliders.Remove(itemId);
        bridge.ProcessItem(item, category);
    }

    private void OnTriggerExit(Collider other)
    {
        RecyclingItemRuntime item = other.GetComponentInParent<RecyclingItemRuntime>();
        if (item == null)
            return;

        int itemId = item.GetInstanceID();
        if (!overlappingColliders.TryGetValue(itemId, out HashSet<int> colliders))
            return;

        colliders.Remove(other.GetInstanceID());
        if (colliders.Count > 0)
            return;

        overlappingColliders.Remove(itemId);
        enteredTimes.Remove(itemId);
    }
}
