using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Knowledge
{
    /// <summary>수첩 왼쪽 책갈피 모양 종족 탭 (RaceTab 프리팹).</summary>
    public class RaceTabView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [Tooltip("선택했을 때 움직이는 부분. 탭 전체 이미지·글자가 들어 있다")]
        [SerializeField] private RectTransform body;
        [SerializeField] private Image background;
        [Tooltip("선택한 탭에만 켜지는 강조 이미지")]
        [SerializeField] private GameObject selectedHighlight;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;

        [Header("선택 강조")]
        [Tooltip("선택한 탭이 옆으로 나오는 거리")]
        [SerializeField] private Vector2 selectedOffset = new Vector2(-24f, 0f);

        private Sprite defaultBackground, defaultIcon;
        private Vector2 basePosition;
        private bool captured;

        public string RaceId { get; private set; }
        public event Action<string> Clicked;

        private void Capture()
        {
            if (captured) return;
            captured = true;
            defaultBackground = background.sprite;
            defaultIcon = icon.sprite;
            basePosition = body.anchoredPosition;
            button.onClick.AddListener(() => Clicked?.Invoke(RaceId));
        }

        public void Bind(RaceMaster race, bool selected)
        {
            Capture();
            RaceId = race.Id;
            nameText.text = race.DisplayName;
            icon.sprite = race.RaceIcon != null ? race.RaceIcon : defaultIcon;
            var tab = selected && race.SelectedTabSprite != null ? race.SelectedTabSprite : race.TabBackgroundSprite;
            background.sprite = tab != null ? tab : defaultBackground;
            selectedHighlight.SetActive(selected);
            body.anchoredPosition = selected ? basePosition + selectedOffset : basePosition;
        }
    }
}
