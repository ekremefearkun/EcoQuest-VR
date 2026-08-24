using UnityEditor;
using UnityEngine;

namespace Denizinyeri.Recycling.Editor
{
    /// <summary>
    /// Atik etiketleme penceresi: sahnede veya Project'te nesneleri sec, kategoriye
    /// tikla. Modeli atiga cevirmek icin gereken her sey (collider, Rigidbody,
    /// XRGrabInteractable, WasteItem) tek tiklamada kurulur.
    /// </summary>
    public sealed class WasteTaggerWindow : EditorWindow
    {
        private const float RowHeight = 32f;

        private string displayNameOverride = string.Empty;
        private bool useCustomMass;
        private float customMass = 0.15f;

        [MenuItem("Tools/Denizinyeri/Atık/Etiketleme Penceresi", false, 1)]
        public static void Open()
        {
            WasteTaggerWindow window = GetWindow<WasteTaggerWindow>();
            window.titleContent = new GUIContent("Atık Etiketle");
            window.minSize = new Vector2(300f, 340f);
            window.Show();
        }

        private void OnSelectionChange()
        {
            Repaint();
        }

        private void OnGUI()
        {
            int selectionCount = CountSelectedGameObjects();

            EditorGUILayout.HelpBox(
                "Sahnede veya Project penceresinde model(ler)i seç, sonra kategoriye tıkla.\n" +
                "Kategori Unity tag'i değil, WasteItem üzerindeki enum alanına yazılır.",
                MessageType.Info);

            EditorGUILayout.LabelField("Seçili nesne", selectionCount.ToString(), EditorStyles.boldLabel);
            EditorGUILayout.Space(4f);

            displayNameOverride = EditorGUILayout.TextField(
                new GUIContent("Görünen ad", "Boş bırakılırsa nesne adından türetilir."),
                displayNameOverride);

            useCustomMass = EditorGUILayout.Toggle(
                new GUIContent("Kütleyi elle gir", "Kapalıyken kategoriye göre varsayılan kütle kullanılır."),
                useCustomMass);

            using (new EditorGUI.DisabledScope(!useCustomMass))
                customMass = EditorGUILayout.Slider("Kütle (kg)", customMass, 0.02f, 1.5f);

            EditorGUILayout.Space(8f);

            using (new EditorGUI.DisabledScope(selectionCount == 0))
            {
                foreach (WasteCategory category in WasteCategoryExtensions.DisplayOrder)
                    DrawCategoryButton(category);
            }

            EditorGUILayout.Space(8f);

            if (GUILayout.Button("Sahne raporu (Console'a yaz)"))
                EditorApplication.ExecuteMenuItem("Tools/Denizinyeri/Atık/Sahne Raporu");
        }

        private void DrawCategoryButton(WasteCategory category)
        {
            Rect row = EditorGUILayout.GetControlRect(false, RowHeight);
            Rect swatch = new(row.x, row.y + 4f, 22f, RowHeight - 8f);
            Rect button = new(row.x + 28f, row.y + 2f, row.width - 28f, RowHeight - 4f);

            EditorGUI.DrawRect(swatch, category.ToDisplayColor());

            float mass = useCustomMass ? customMass : WasteTagger.DefaultMass(category);
            if (!GUI.Button(button, $"{category.ToTurkishName()}   ({mass:0.00} kg)"))
                return;

            int applied = WasteTagger.ApplyToSelection(category, mass, displayNameOverride);
            Debug.Log($"[Denizinyeri] {applied} nesne {category.ToTurkishName()} atığı olarak etiketlendi.");
        }

        private static int CountSelectedGameObjects()
        {
            int count = 0;
            foreach (Object selected in Selection.objects)
            {
                if (selected is GameObject)
                    count++;
            }

            return count;
        }
    }
}
