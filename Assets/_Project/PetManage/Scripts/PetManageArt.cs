using System;
using Gacha.Core;
using UnityEngine;

namespace PetManage
{
    /// <summary>
    /// 펫 관리 화면 그림 모음 (Intro/Sprites/UI/System/펫 관리). PetManageScreen이 들고 있다가 Awake에서 Current로 알린다.
    /// 그림이 비어 있으면 칸 · 상세는 예전처럼 색으로 그린다.
    /// </summary>
    [Serializable]
    public class PetManageArt
    {
        public static PetManageArt Current;

        [Header("칸")]
        public Sprite slotNormal;
        public Sprite slotSelected;
        public Sprite slotEmpty;
        public Sprite lockBig;

        [Header("속성 (PetElement 순서: None, 불, 물, 대지, 바람, 빛)")]
        public Sprite[] elementIcons = new Sprite[6];
        public Sprite[] elementChips = new Sprite[6];

        [Header("상세")]
        public Sprite portraitNormal;
        public Sprite portraitRare;
        public Sprite gradeNormal;
        public Sprite gradeRare;

        [Header("기타")]
        public Sprite glassButton;

        public bool Ready => slotNormal != null;

        public Sprite ElementIcon(PetElement e) => Pick(elementIcons, (int)e);
        public Sprite ElementChip(PetElement e) => Pick(elementChips, (int)e) ?? Pick(elementChips, (int)PetElement.Earth);
        public Sprite Portrait(PetGrade g) => g == PetGrade.Normal ? portraitNormal : (portraitRare != null ? portraitRare : portraitNormal);
        public Sprite Grade(PetGrade g) => g == PetGrade.Normal ? gradeNormal : (gradeRare != null ? gradeRare : gradeNormal);

        private static Sprite Pick(Sprite[] list, int i) => list != null && i >= 0 && i < list.Length ? list[i] : null;

        /// <summary>일 칩 색 (일마다 어울리는 속성색, 임시 매핑).</summary>
        public static PetElement WorkElement(PetWork work)
        {
            switch (work)
            {
                case PetWork.TomatoFarming:
                case PetWork.FireChiliFarming:
                case PetWork.Cooking: return PetElement.Fire;
                case PetWork.Refilling: return PetElement.Water;
                case PetWork.MushroomFarming:
                case PetWork.CabbageFarming: return PetElement.Wind;
                case PetWork.WheatFarming:
                case PetWork.HoneyAppleFarming: return PetElement.Light;
                default: return PetElement.Earth;
            }
        }
    }
}
