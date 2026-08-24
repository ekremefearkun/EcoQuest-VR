using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Denizinyeri.Recycling.Editor
{
    /// <summary>
    /// Atik listesi Inspector'i: prefablari surukleyip birakma alani, klasor
    /// tarama dugmesi ve kategori basina ozet.
    /// </summary>
    [CustomEditor(typeof(WasteCatalog))]
    public sealed class WasteCatalogInspector : UnityEditor.Editor
    {
        private const string PrefabFolder = "Assets/Denizinyeri/Prefabs";

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var catalog = (WasteCatalog)target;

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Listeye ekle", EditorStyles.boldLabel);

            DrawDropArea(catalog);

            if (GUILayout.Button($"{PrefabFolder} içindeki atık prefablarını tara"))
                ScanPrefabFolder(catalog);

            EditorGUILayout.Space(8f);
            DrawSummary(catalog);
        }

        private void DrawDropArea(WasteCatalog catalog)
        {
            Rect area = GUILayoutUtility.GetRect(0f, 46f, GUILayout.ExpandWidth(true));
            GUI.Box(area, "Modelleri buraya sürükle");

            Event current = Event.current;
            if (current.type != EventType.DragUpdated && current.type != EventType.DragPerform)
                return;
            if (!area.Contains(current.mousePosition))
                return;

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (current.type != EventType.DragPerform)
                return;

            DragAndDrop.AcceptDrag();

            int added = 0;
            Undo.RecordObject(catalog, "Atık listesine ekle");
            foreach (Object dragged in DragAndDrop.objectReferences)
            {
                if (dragged is GameObject prefab && TryAdd(catalog, prefab))
                    added++;
            }

            EditorUtility.SetDirty(catalog);
            current.Use();
            Debug.Log($"[Denizinyeri] Listeye {added} model eklendi.");
        }

        private static void ScanPrefabFolder(WasteCatalog catalog)
        {
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
            {
                Debug.LogWarning($"[Denizinyeri] {PrefabFolder} bulunamadı.");
                return;
            }

            int added = 0;
            Undo.RecordObject(catalog, "Atık listesini tara");

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                    continue;

                // Kutular atik degil; yalnizca atik adaylarini al.
                if (prefab.GetComponent<RecycleBin>() != null || prefab.name.StartsWith("P_Kutu", System.StringComparison.Ordinal))
                    continue;
                if (prefab.GetComponent<WasteItem>() == null && !prefab.name.Contains("Cop") && !prefab.name.Contains("Sise"))
                    continue;

                if (TryAdd(catalog, prefab))
                    added++;
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log(added == 0
                ? "[Denizinyeri] Eklenecek yeni atık prefabı bulunamadı."
                : $"[Denizinyeri] Listeye {added} atık prefabı eklendi. Kategorilerini kontrol et.");
        }

        /// <summary>Prefabta WasteItem varsa kategorisini oradan alir, yoksa Plastik varsayar.</summary>
        private static bool TryAdd(WasteCatalog catalog, GameObject prefab)
        {
            WasteItem existing = prefab.GetComponent<WasteItem>();
            WasteCategory category = existing != null ? existing.Category : WasteCategory.Plastic;
            string displayName = existing != null ? existing.DisplayName : WasteSetup.SuggestDisplayName(prefab, category);

            return catalog.TryAddEntry(prefab, category, displayName, WasteSetup.DefaultMass(category));
        }

        private static void DrawSummary(WasteCatalog catalog)
        {
            var counts = new Dictionary<WasteCategory, int>();
            foreach (WasteCatalog.Entry entry in catalog.Entries)
            {
                if (entry.IsValid)
                    counts[entry.category] = counts.GetValueOrDefault(entry.category) + 1;
            }

            EditorGUILayout.LabelField("Kategori dağılımı", EditorStyles.boldLabel);
            foreach (WasteCategory category in WasteCategoryExtensions.DisplayOrder)
            {
                int count = counts.GetValueOrDefault(category);
                Rect row = EditorGUILayout.GetControlRect(false, 18f);
                EditorGUI.DrawRect(new Rect(row.x, row.y + 2f, 14f, 14f), category.ToDisplayColor());
                EditorGUI.LabelField(
                    new Rect(row.x + 20f, row.y, row.width - 20f, row.height),
                    $"{category.ToTurkishName()}: {count} model" + (count == 0 ? "   ← bu kategoride atık doğmaz" : string.Empty));
            }
        }
    }
}
