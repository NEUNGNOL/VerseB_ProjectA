using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Farm
{
    /// <summary>
    /// 해금된 밭을 눌렀을 때: 밭 상태, 배치된 펫, 재배 효율, 씨앗 고르기(빈 밭), 수령·재배 취소·펫 배치 버튼.
    /// </summary>
    public class FieldInfoPopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text petText;
        [SerializeField] private Image petPortrait;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text efficiencyText;
        [Header("씨앗 고르기 (빈 밭)")]
        [SerializeField] private GameObject seedListGroup;
        [Tooltip("씨앗 버튼 템플릿 (Icon / Name / Count 자식)")]
        [SerializeField] private Button seedButtonTemplate;
        [SerializeField] private TMP_Text noSeedText;
        [Header("버튼")]
        [SerializeField] private Button collectButton;
        [SerializeField] private Button cancelSeedButton;
        [SerializeField] private Button placePetButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Sprite fallbackIcon;

        private readonly List<Button> seedButtons = new List<Button>();
        private float refreshTimer;
        private FarmContext ctx;

        public string FieldId { get; private set; }
        public bool IsOpen => gameObject.activeSelf;
        public IReadOnlyList<Button> SeedButtons => seedButtons;
        public string StatusText => statusText != null ? statusText.text : "";

        public event Action<string, string> SeedChosen;   // fieldId, seedId
        public event Action<string> CollectRequested;
        public event Action<string> CancelSeedRequested;
        public event Action<string> PlacePetRequested;

        private void Awake()
        {
            collectButton.onClick.AddListener(() => CollectRequested?.Invoke(FieldId));
            cancelSeedButton.onClick.AddListener(() => CancelSeedRequested?.Invoke(FieldId));
            placePetButton.onClick.AddListener(() => { var id = FieldId; Close(); PlacePetRequested?.Invoke(id); });
            closeButton.onClick.AddListener(Close);
        }

        public void Open(FarmContext context, string fieldId)
        {
            ctx = context;
            FieldId = fieldId;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Refresh();
        }

        public void Close() => gameObject.SetActive(false);

        private void Update()
        {
            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer < 1f) return;
            refreshTimer = 0f;
            Refresh();
        }

        public void Refresh()
        {
            if (ctx == null || !gameObject.activeSelf) return;
            var f = ctx.Field(FieldId);
            ctx.Db.TryGetField(FieldId, out var page, out var def);
            var state = FarmProductionService.EffectiveState(ctx, f);
            if (titleText != null) titleText.text = $"{page?.DisplayName} · {def?.displayName}";
            var pet = ctx.GetPet(f?.petInstanceId);
            var info = ctx.PetInfo(pet);
            if (petText != null) petText.text = pet == null ? "배치된 펫 없음" : $"{info?.DisplayName ?? pet.petId}  Lv.{pet.level}";
            if (petPortrait != null)
            {
                petPortrait.gameObject.SetActive(pet != null);
                if (info != null && info.Portrait != null) petPortrait.sprite = info.Portrait;
            }
            var seed = ctx.Seeds?.Find(f?.seedId);
            string seedName = seed != null ? seed.DisplayName : f?.seedId;
            string status = state switch
            {
                FieldState.Empty when f != null && f.autoStopped => "씨앗이 부족해 자동 재배가 멈췄어요. 씨앗을 골라 주세요.",
                FieldState.Empty => "빈 밭이에요. 심을 씨앗을 골라 주세요.",
                FieldState.Reserved => $"{seedName} 예약됨 · 펫을 배치하면 재배를 시작해요.",
                FieldState.Growing => $"{seedName} 재배 중 · 남은 시간 {FieldStatusUI.FormatTime(FarmProductionService.RemainingSeconds(ctx, f))}",
                FieldState.Ready => $"{seedName} 재배 완료! 수확물 {f.yieldAmount}개를 받을 수 있어요.",
                _ => "",
            };
            if (statusText != null) statusText.text = status;
            if (efficiencyText != null)
            {
                string eff = "";
                if ((state == FieldState.Growing || state == FieldState.Ready) && seed != null)
                {
                    // 재배를 시작할 때 확정한 배율로 보여 준다 (재배 중 레벨이 올라도 이번 재배 시간은 그대로).
                    float saved = FarmEfficiency.SavedMultiplier(f, seed);
                    eff = FarmEfficiencyText.Describe(seed.GrowthMinutes * 60L, saved);
                    // 내역은 지금 펫으로 다시 계산해서, 저장된 배율과 같을 때만 붙인다.
                    var current = FarmProductionService.ComputeFor(ctx, f.petInstanceId, seed);
                    string detail = Mathf.Abs(current.timeMultiplier - saved) < 0.001f ? FarmEfficiencyText.Breakdown(current.parts) : "";
                    if (!string.IsNullOrEmpty(detail)) eff += "\n" + detail;
                }
                efficiencyText.text = eff;
            }
            collectButton.gameObject.SetActive(state == FieldState.Ready);
            cancelSeedButton.gameObject.SetActive(state == FieldState.Reserved || state == FieldState.Growing);
            placePetButton.gameObject.SetActive(true);
            bool chooseSeed = state == FieldState.Empty;
            if (seedListGroup != null) seedListGroup.SetActive(chooseSeed);
            if (chooseSeed) BuildSeeds();
        }

        private void BuildSeeds()
        {
            if (seedButtonTemplate == null) return;
            seedButtonTemplate.gameObject.SetActive(false);
            var owned = SeedInventory.Collect(ctx.Main, ctx.Seeds);
            owned.RemoveAll(o => o.seed == null);
            while (seedButtons.Count < owned.Count)
            {
                var b = Instantiate(seedButtonTemplate, seedButtonTemplate.transform.parent);
                seedButtons.Add(b);
            }
            for (int i = 0; i < seedButtons.Count; i++)
            {
                var b = seedButtons[i];
                bool on = i < owned.Count;
                b.gameObject.SetActive(on);
                if (!on) continue;
                var o = owned[i];
                b.name = "Seed_" + o.id;
                var icon = b.transform.Find("Icon")?.GetComponent<Image>();
                if (icon != null) icon.sprite = o.seed.Icon != null ? o.seed.Icon : fallbackIcon;
                var nameText = b.transform.Find("Name")?.GetComponent<TMP_Text>();
                if (nameText != null) nameText.text = o.seed.DisplayName;
                var countText = b.transform.Find("Count")?.GetComponent<TMP_Text>();
                if (countText != null) countText.text = "x" + o.count;
                string seedId = o.id;
                b.onClick.RemoveAllListeners();
                b.onClick.AddListener(() => SeedChosen?.Invoke(FieldId, seedId));
            }
            if (noSeedText != null) noSeedText.gameObject.SetActive(owned.Count == 0);
        }
    }
}
