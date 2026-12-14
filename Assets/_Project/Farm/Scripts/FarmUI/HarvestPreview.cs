using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 수령 가능한 수확물 미리보기 (모든 페이지 합산). Item Template(Icon + Count)을 종류 수만큼 복제한다.
    /// </summary>
    public class HarvestPreview : MonoBehaviour
    {
        [SerializeField] private RectTransform itemTemplate;
        [SerializeField] private TMP_Text emptyLabel;
        [Tooltip("최대 표시 종류 수 (넘으면 +N 표시)")]
        [Min(1)] [SerializeField] private int maxItems = 5;
        [Tooltip("{0}=개수")]
        [SerializeField] private string countFormat = "x{0}";
        [SerializeField] private Sprite fallbackIcon;

        private readonly List<RectTransform> items = new List<RectTransform>();
        public int ShownKinds { get; private set; }
        public int TotalAmount { get; private set; }

        public void Show(IReadOnlyList<HarvestEntry> entries, SeedDatabase seeds)
        {
            if (itemTemplate == null) return;
            itemTemplate.gameObject.SetActive(false);
            ShownKinds = entries.Count;
            TotalAmount = 0;
            foreach (var e in entries) TotalAmount += e.amount;
            int show = Mathf.Min(entries.Count, maxItems);
            while (items.Count < show)
            {
                var it = Instantiate(itemTemplate, itemTemplate.parent);
                it.name = "HarvestItem_" + (items.Count + 1);
                items.Add(it);
            }
            for (int i = 0; i < items.Count; i++)
            {
                bool on = i < show;
                items[i].gameObject.SetActive(on);
                if (!on) continue;
                var e = entries[i];
                var seed = seeds != null ? seeds.Find(e.seedId) : null;
                var icon = items[i].Find("Icon")?.GetComponent<Image>();
                var count = items[i].Find("Count")?.GetComponent<TMP_Text>();
                if (icon != null)
                {
                    var s = seed != null ? (seed.CropIcon != null ? seed.CropIcon : seed.Icon) : null;
                    icon.sprite = s != null ? s : fallbackIcon;
                }
                string label = string.Format(countFormat, e.amount);
                if (i == show - 1 && entries.Count > show) label += $" +{entries.Count - show}";
                if (count != null) count.text = label;
            }
            if (emptyLabel != null) emptyLabel.gameObject.SetActive(entries.Count == 0);
        }
    }
}
