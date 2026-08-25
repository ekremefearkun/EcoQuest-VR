using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Yan yana secenek dugmeleri. VR'da acilir liste (Dropdown) isin ucuyla zor
    /// kullaniliyor; tum secenekler ekranda dururken tek dokunusla secilebiliyor.
    /// </summary>
    public sealed class SegmentedControl : MonoBehaviour
    {
        [Serializable]
        public sealed class Segment
        {
            public Button button;
            public Image background;
            public TMP_Text label;
        }

        [SerializeField] private List<Segment> segments = new();
        [SerializeField] private Color selectedColor = new(0.16f, 0.78f, 0.55f, 1f);
        [SerializeField] private Color unselectedColor = new(1f, 1f, 1f, 0.08f);
        [SerializeField] private Color selectedTextColor = new(0.04f, 0.11f, 0.09f);
        [SerializeField] private Color unselectedTextColor = new(0.85f, 0.9f, 0.89f);

        private int value;

        /// <summary>Kullanici secim yaptiginda tetiklenir; koddan yapilan atamada tetiklenmez.</summary>
        public event Action<int> ValueChanged;

        public int Value => value;
        public int SegmentCount => segments.Count;

        public void Configure(IEnumerable<Segment> newSegments, Color selected, Color unselected, Color selectedText, Color unselectedText)
        {
            segments.Clear();
            segments.AddRange(newSegments);
            selectedColor = selected;
            unselectedColor = unselected;
            selectedTextColor = selectedText;
            unselectedTextColor = unselectedText;
            Bind();
        }

        private void Awake()
        {
            Bind();
        }

        private void Bind()
        {
            for (int index = 0; index < segments.Count; index++)
            {
                int captured = index;
                Segment segment = segments[index];
                if (segment?.button == null)
                    continue;

                segment.button.onClick.RemoveAllListeners();
                segment.button.onClick.AddListener(() => Select(captured, true));
            }

            Refresh();
        }

        /// <summary>Koddan secim: olay tetiklenmez, sonsuz donguye girmeyelim.</summary>
        public void SetValueWithoutNotify(int newValue)
        {
            value = Mathf.Clamp(newValue, 0, Mathf.Max(0, segments.Count - 1));
            Refresh();
        }

        private void Select(int newValue, bool notify)
        {
            if (newValue == value)
                return;

            value = Mathf.Clamp(newValue, 0, Mathf.Max(0, segments.Count - 1));
            Refresh();
            if (notify)
                ValueChanged?.Invoke(value);
        }

        private void Refresh()
        {
            for (int index = 0; index < segments.Count; index++)
            {
                Segment segment = segments[index];
                if (segment == null)
                    continue;

                bool selected = index == value;
                if (segment.background != null)
                    segment.background.color = selected ? selectedColor : unselectedColor;
                if (segment.label != null)
                    segment.label.color = selected ? selectedTextColor : unselectedTextColor;
            }
        }
    }
}
