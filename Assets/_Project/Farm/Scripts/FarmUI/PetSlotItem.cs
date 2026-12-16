using System;
using Gacha.Core;
using ProjectA.Data.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 펫 배치창 왼쪽 보유 펫 카드 한 칸 (공통 프리팹 PetSlot).
    /// 펫이 있으면 별(등급: 노멀 1·희귀 2·신화 3)·초상화·이름·레벨·속성 아이콘·배치 상태를, 없으면 빈 칸 이미지(Empty Group)를 보여 준다.
    /// 배경·선택 강조·체크·상태 띠 이미지는 각 Image에서 교체.
    /// </summary>
    public class PetSlotItem : MonoBehaviour
    {
        [SerializeField] private Button button;
        [Tooltip("펫이 있을 때 보이는 묶음")]
        [SerializeField] private GameObject filledGroup;
        [Tooltip("빈 칸일 때 보이는 묶음")]
        [SerializeField] private GameObject emptyGroup;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private Image elementIcon;
        [Tooltip("희귀도 별 (앞에서부터 희귀도 단계만큼 켜짐)")]
        [SerializeField] private Image[] stars;
        [Tooltip("배치 상태 띠 (식당 배치 / 농장 배치). 대기 중이면 숨김")]
        [SerializeField] private Image statusTag;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Color farmTagColor = new Color(0.42f, 0.62f, 0.3f);
        [SerializeField] private Color kitchenTagColor = new Color(0.4f, 0.33f, 0.27f);
        [Tooltip("선택 강조 (테두리)")]
        [SerializeField] private GameObject selectedHighlight;
        [Tooltip("선택 체크 표시")]
        [SerializeField] private GameObject selectedCheck;
        [SerializeField] private Sprite fallbackPortrait;

        public string PetInstanceId { get; private set; }
        public bool IsEmpty => PetInstanceId == null;
        public bool Selected => selectedHighlight != null && selectedHighlight.activeSelf;
        public event Action<PetSlotItem> Clicked;

        private void Awake() => button.onClick.AddListener(() => { if (!IsEmpty) Clicked?.Invoke(this); });

        public void Setup(FarmContext ctx, PetState pet, ElementIconSet elements)
        {
            PetInstanceId = pet.instanceId;
            name = "PetSlot_" + pet.instanceId;
            Set(filledGroup, true);
            Set(emptyGroup, false);
            var info = ctx.PetInfo(pet);
            if (portrait != null) portrait.sprite = info != null && info.Portrait != null ? info.Portrait : fallbackPortrait;
            if (nameText != null) nameText.text = info != null ? info.DisplayName : pet.petId;
            if (levelText != null) levelText.text = $"Lv.{pet.level}";
            var el = elements != null && info != null ? elements.Get(FarmPetInfo.ToCropElement(info.MainElement)) : null;
            if (elementIcon != null)
            {
                elementIcon.gameObject.SetActive(el != null && el.icon != null);
                if (el != null) { elementIcon.sprite = el.icon; elementIcon.color = el.tint; }
            }
            SetStars(stars, info != null ? GradeStars(info.Grade) : 0);
            bool kitchen = FarmContext.IsAssignedElsewhere(pet);
            bool farm = !kitchen && ctx.Farm.FindByPet(pet.instanceId) != null;
            if (statusTag != null)
            {
                statusTag.gameObject.SetActive(kitchen || farm);
                statusTag.color = farm ? farmTagColor : kitchenTagColor;
            }
            if (statusText != null) statusText.text = kitchen ? (pet.assignment == "kitchen" ? "식당 배치" : pet.assignment) : farm ? "농장 배치" : "";
        }

        /// <summary>빈 칸 (보유 펫보다 칸이 많을 때).</summary>
        public void SetEmpty()
        {
            PetInstanceId = null;
            name = "PetSlot_Empty";
            Set(filledGroup, false);
            Set(emptyGroup, true);
            SetSelected(false);
        }

        public void SetSelected(bool on)
        {
            Set(selectedHighlight, on);
            Set(selectedCheck, on);
        }

        /// <summary>등급별 별 수: 노멀 1, 희귀 2, 신화 3.</summary>
        public static int GradeStars(PetGrade grade) => (int)grade + 1;

        /// <summary>별 이미지를 앞에서부터 count개만 켠다.</summary>
        public static void SetStars(Image[] stars, int count)
        {
            if (stars == null) return;
            for (int i = 0; i < stars.Length; i++) if (stars[i] != null) stars[i].gameObject.SetActive(i < count);
        }

        private static void Set(GameObject go, bool on) { if (go != null && go.activeSelf != on) go.SetActive(on); }
    }
}
