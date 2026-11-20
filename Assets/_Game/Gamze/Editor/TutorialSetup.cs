using System.Linq;
using Denizinyeri.Menu;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Installs the optional tutorial: a <see cref="TutorialController"/> in the first level and a
/// "replay tutorial" button on the main menu home page (styled as a copy of the existing menu
/// buttons, wired with a persistent listener). Idempotent.
/// Batch: -executeMethod TutorialSetup.SetupBatch
/// </summary>
public static class TutorialSetup
{
    private const string FirstLevelScene = "Assets/_Game/Gamze/Scenes/ClassScene.unity";
    private const string MenuScene = "Assets/_Game/Gamze/Scenes/LoginScene.unity";
    private const string FontPath = "Assets/Denizinyeri/Menu/Fonts/F_Menu_TurkishDynamic.asset";
    private const string MarkerMaterialPath = "Assets/Denizinyeri/Menu/Materials/M_TutorialMarker.mat";
    private const string ButtonName = "Dugme_Alistirma";

    [MenuItem("Tools/RecycleGame/Install Tutorial")]
    public static void SetupFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        Setup();
    }

    public static void SetupBatch()
    {
        try
        {
            Setup();
            EditorApplication.Exit(0);
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[TutorialSetup] FAILED: " + exception);
            EditorApplication.Exit(1);
        }
    }

    public static void Setup()
    {
        Material marker = MarkerMaterial();
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
            throw new System.Exception("Turkish menu font missing: " + FontPath);

        // First level: tutorial controller.
        Scene level = EditorSceneManager.OpenScene(FirstLevelScene, OpenSceneMode.Single);
        TutorialController controller = Object.FindFirstObjectByType<TutorialController>(FindObjectsInactive.Include);
        if (controller == null)
        {
            var go = new GameObject("Alistirma (Tutorial)");
            SceneManager.MoveGameObjectToScene(go, level);
            controller = go.AddComponent<TutorialController>();
        }

        var so = new SerializedObject(controller);
        so.FindProperty("font").objectReferenceValue = font;
        so.FindProperty("markerMaterial").objectReferenceValue = marker;
        // The UGUI default rounded sprite only exists as an editor built-in; serialize it so builds have it.
        so.FindProperty("panelSprite").objectReferenceValue = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(level);
        EditorSceneManager.SaveScene(level);
        Debug.Log("[TutorialSetup] controller installed in " + level.name);

        // Main menu: replay button on the home page, below the tip line.
        Scene menu = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
        MainMenuController mainMenu = Object.FindFirstObjectByType<MainMenuController>(FindObjectsInactive.Include);
        Transform home = menu.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "Sayfa_home");
        Transform styleSource = home != null ? home.Find("Dugme_2") : null;
        if (mainMenu == null || home == null || styleSource == null)
            throw new System.Exception("Main menu home page / button template not found");

        Transform existing = home.Find(ButtonName);
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);

        GameObject buttonGo = Object.Instantiate(styleSource.gameObject, home);
        buttonGo.name = ButtonName;
        var rect = (RectTransform)buttonGo.transform;
        rect.anchoredPosition = new Vector2(0f, -500f);
        rect.sizeDelta = new Vector2(640f, 88f);

        TMP_Text label = buttonGo.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "Label");
        if (label != null)
            label.text = "ALIŞTIRMAYI BAŞLAT";

        // TryGetComponent: in the editor GetComponent returns a "fake null" that ?? would keep.
        if (!mainMenu.TryGetComponent(out TutorialMenuEntry entry))
            entry = mainMenu.gameObject.AddComponent<TutorialMenuEntry>();
        var entrySo = new SerializedObject(entry);
        entrySo.FindProperty("controller").objectReferenceValue = mainMenu;
        entrySo.ApplyModifiedPropertiesWithoutUndo();

        Button button = buttonGo.GetComponent<Button>();
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        UnityEventTools.AddPersistentListener(button.onClick, entry.StartTutorial);

        EditorSceneManager.MarkSceneDirty(menu);
        EditorSceneManager.SaveScene(menu);
        Debug.Log("[TutorialSetup] main menu replay button installed");
    }

    private static Material MarkerMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MarkerMaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(material, MarkerMaterialPath);
        }

        material.SetColor("_BaseColor", new Color(0.36f, 0.95f, 0.55f));
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }
}
