using System.Collections.Generic;
using UnityEngine;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Bolum kartlarini katalogdan uretir. Katalog degistiginde sahneyi yeniden
    /// kurmak gerekmez; sayfa her acildiginda liste tazelenir.
    /// </summary>
    public sealed class MenuLevelList : MonoBehaviour
    {
        [SerializeField] private MainMenuController controller;
        [SerializeField] private RectTransform container;
        [SerializeField] private MenuLevelCard cardPrefab;

        private readonly List<MenuLevelCard> spawned = new();

        public void Configure(MainMenuController menuController, RectTransform cardContainer, MenuLevelCard prefab)
        {
            controller = menuController;
            container = cardContainer;
            cardPrefab = prefab;
        }

        private void OnEnable()
        {
            Rebuild();
        }

        public void Rebuild()
        {
            if (controller == null || container == null || cardPrefab == null || controller.Catalog == null)
                return;

            IReadOnlyList<LevelEntry> entries = controller.Catalog.Entries;

            // Kart sayisi katalogla ayni degilse listeyi bastan kur; ayniysa
            // yalnizca icerik tazelenir, boylece her acilista GC yuku olmaz.
            if (spawned.Count != entries.Count)
            {
                foreach (MenuLevelCard card in spawned)
                {
                    if (card != null)
                        Destroy(card.gameObject);
                }

                spawned.Clear();
                for (int index = 0; index < entries.Count; index++)
                {
                    MenuLevelCard card = Instantiate(cardPrefab, container);
                    card.gameObject.name = $"LevelCard_{index + 1:00}";
                    card.gameObject.SetActive(true);
                    spawned.Add(card);
                }
            }

            int totalStars = MenuProgress.TotalStars(controller.Catalog);
            for (int index = 0; index < entries.Count; index++)
                spawned[index].Bind(entries[index], controller, totalStars);
        }
    }
}
