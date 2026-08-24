using UnityEditor;
using UnityEngine;

namespace Denizinyeri.Recycling.Editor
{
    /// <summary>
    /// WasteItem'in Inspector'ina kategori rengini ve sahnede o kategoriyi kabul
    /// eden kutu olup olmadigini ekler. Yanlis kategori secildiginde atigin hicbir
    /// kutuya atilamayacagi tur baslamadan gorunur.
    /// </summary>
    [CustomEditor(typeof(WasteItem))]
    [CanEditMultipleObjects]
    public sealed class WasteItemInspector : UnityEditor.Editor
    {
        private SerializedProperty categoryProperty;

        private void OnEnable()
        {
            categoryProperty = serializedObject.FindProperty("category");
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            if (categoryProperty == null || categoryProperty.hasMultipleDifferentValues)
                return;

            var category = (WasteCategory)categoryProperty.enumValueIndex;
            if (!System.Enum.IsDefined(typeof(WasteCategory), category))
                return;

            EditorGUILayout.Space(6f);

            Rect row = EditorGUILayout.GetControlRect(false, 20f);
            Rect swatch = new(row.x, row.y + 2f, 18f, 16f);
            EditorGUI.DrawRect(swatch, category.ToDisplayColor());
            EditorGUI.LabelField(
                new Rect(row.x + 24f, row.y, row.width - 24f, row.height),
                $"{category.ToTurkishName()} kutusuna gitmeli");

            if (!HasMatchingBin(category))
            {
                EditorGUILayout.HelpBox(
                    $"Sahnede {category.ToTurkishName()} kabul eden kutu yok. Bu atık hiçbir kutuya atılamaz.",
                    MessageType.Warning);
            }
        }

        private static bool HasMatchingBin(WasteCategory category)
        {
            var bins = FindObjectsByType<RecycleBin>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (RecycleBin bin in bins)
            {
                if (bin.AcceptedCategory == category)
                    return true;
            }

            return false;
        }
    }
}
