using System;
using ProjectA.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 씨앗 상품 카드 하나 (SeedItemCard 프리팹). 상점이 12장만 만들어 페이지마다 다시 채운다.
    /// 이미지(카드 배경·테두리·잠금 아이콘)는 프리팹에서 교체하고, 이 스크립트는 데이터만 넣는다.
    /// </summary>
    public class SeedItemCard : MonoBehaviour
    {
        [SerializeField] private Button button;
        [Tooltip("씨앗별 아이콘 (데이터의 Icon, 없으면 회색 임시 이미지)")]
        [SerializeField] private ImagePlaceholder seedIcon;
        [SerializeField] private TMP_Text seedName;
        [SerializeField] private TMP_Text priceText;
        [Tooltip("선택했을 때 켜지는 강조 테두리")]
        [SerializeField] private GameObject selectedBorder;
        [Tooltip("선택했을 때 켜지는 체크 아이콘 (비워도 됨)")]
        [SerializeField] private GameObject checkIcon;
        [Tooltip("잠금 상태일 때 켜지는 아이콘 묶음")]
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private TMP_Text lockText;
        [Tooltip("골드가 부족해서 지금 살 수 없을 때 켜지는 표시")]
        [SerializeField] private GameObject unavailableMark;

        [Header("문구·색")]
        [Tooltip("{0}=가격")]
        [SerializeField] private string priceFormat = "G {0}";
        [Tooltip("{0}=필요 레벨")]
        [SerializeField] private string levelFormat = "Lv.{0}";
        [SerializeField] private Color priceNormalColor = Color.white;
        [SerializeField] private Color priceShortColor = new Color(1f, 0.55f, 0.55f);

        private Action<SeedItemCard> onClick;

        public SeedData Seed { get; private set; }
        /// <summary>잠긴 씨앗 (선택 불가)</summary>
        public bool Locked { get; private set; }
        public bool Selected { get; private set; }

        public void SetClickHandler(Action<SeedItemCard> handler) => onClick = handler;

        /// <summary>카드에 씨앗을 넣는다. locked/affordable은 상점이 계산해서 준다.</summary>
        public void Bind(SeedData seed, bool locked, bool affordable, bool selected)
        {
            Seed = seed;
            Locked = locked;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            name = "SeedItemCard_" + seed.Id;
            seedIcon.SetSprite(seed.Icon); // 아이콘이 없으면 프리팹의 임시 이미지("ICON")
            seedName.text = seed.DisplayName;
            priceText.text = string.Format(priceFormat, seed.Price.ToString("N0"));
            priceText.color = locked || affordable ? priceNormalColor : priceShortColor;
            if (lockIcon != null) lockIcon.SetActive(locked);
            if (lockText != null) lockText.text = seed.UnlockCondition.ShortText(levelFormat);
            if (unavailableMark != null) unavailableMark.SetActive(!locked && !affordable);
            SetSelected(selected);
        }

        /// <summary>마지막 페이지의 남는 칸: 숨긴다 (Grid 칸 크기는 고정이라 나머지 카드 위치는 그대로).</summary>
        public void Clear()
        {
            Seed = null;
            Locked = false;
            Selected = false;
            name = "SeedItemCard_Empty";
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        public void SetSelected(bool selected)
        {
            Selected = selected;
            if (selectedBorder != null && selectedBorder.activeSelf != selected) selectedBorder.SetActive(selected);
            if (checkIcon != null && checkIcon.activeSelf != selected) checkIcon.SetActive(selected);
        }

        /// <summary>Button onClick (프리팹에서 연결).</summary>
        public void OnClick()
        {
            if (Seed != null) onClick?.Invoke(this);
        }
    }
}
