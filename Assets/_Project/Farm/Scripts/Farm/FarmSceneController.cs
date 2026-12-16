using System.Collections.Generic;
using System.Linq;
using ProjectA.Core;
using ProjectA.Data.Save;
using ProjectA.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectA.Farm
{
    /// <summary>
    /// 농장 씬의 시작점 (FarmSystems). 데이터·재배 로직(서비스)과 화면(페이지·HUD·팝업)을 연결한다.
    /// - 모든 페이지가 하나의 FarmContext(같은 씨앗·펫·코인 데이터)를 쓴다.
    /// - 재배는 FarmProductionService가 시각으로 관리하므로 보고 있는 페이지와 상관없이 진행된다.
    /// </summary>
    public class FarmSceneController : MonoBehaviour
    {
        [Header("데이터")]
        [Tooltip("씨앗 상점과 같은 씨앗 Master 데이터")]
        [SerializeField] private SeedDatabase database;
        [Tooltip("농장 페이지·밭·펫 Master 데이터")]
        [SerializeField] private FarmDatabase farmDatabase;

        [Header("시스템")]
        [SerializeField] private FarmPageController pageController;
        [SerializeField] private FarmProductionService production;
        [SerializeField] private FarmPlacementService placement;
        [SerializeField] private FarmUnlockService unlock;

        [Header("UI")]
        [SerializeField] private FarmHud hud;
        [SerializeField] private FieldStatusLayer statusLayer;
        [SerializeField] private SeedWarehousePanel seedWarehouse;
        [SerializeField] private PetPlacementPanel petPanel;
        [SerializeField] private FieldUnlockPopup unlockPopup;
        [SerializeField] private FieldInfoPopup fieldInfo;
        [SerializeField] private FarmDialog replacementPopup;
        [SerializeField] private FarmDialog messagePopup;
        [SerializeField] private AcquisitionPopup acquisitionPopup;
        [SerializeField] private PetManagementLink petManagement;

        [Header("이동")]
        [Tooltip("로비가 있는 씬 이름")]
        [SerializeField] private string entrySceneName = "Entry";

        [Header("테스트 (에디터·개발 빌드에서만)")]
        [Tooltip("켜면 처음 들어올 때 테스트용 펫을 지급한다 (펫 획득 기능이 생기면 끄세요)")]
        [SerializeField] private bool grantTestPets = true;
        [SerializeField] private List<string> testPetIds = new List<string> { "pet_hwarong", "pet_mongsil", "pet_popo", "pet_mole" };

        [Header("Web")]
        [SerializeField] private int targetFrameRate = 60;

        private SaveService save;
        private float uiTimer;

        public FarmContext Context { get; private set; }
        public FarmPageController Pages => pageController;
        public FarmProductionService Production => production;
        public FarmPlacementService Placement => placement;
        public FarmUnlockService Unlock => unlock;
        public FarmHud Hud => hud;
        public FieldStatusLayer StatusLayer => statusLayer;
        public SeedWarehousePanel Warehouse => seedWarehouse;
        public PetPlacementPanel PetPanel => petPanel;
        public FieldUnlockPopup UnlockPopup => unlockPopup;
        public FieldInfoPopup FieldInfo => fieldInfo;
        public FarmDialog ReplacementPopup => replacementPopup;
        public FarmDialog MessagePopup => messagePopup;
        public AcquisitionPopup Acquisition => acquisitionPopup;
        public PetManagementLink PetManagement => petManagement;

        /// <summary>펫 배치 모드에서 고른 펫 (null = 배치 모드 아님). 페이지를 옮겨도 유지된다.</summary>
        public string PlacingPetId { get; private set; }

        private void Awake()
        {
            Application.targetFrameRate = targetFrameRate;
            save = GameSession.GetOrCreateSave();
            // 농장 씬을 에디터에서 바로 실행한 경우: 아직 불러오지 않았으면 여기서 불러온다.
            if (save.Status == SaveLoadStatus.NotLoaded) save.Load();
            seedWarehouse.Initialize();
            seedWarehouse.Close();
            foreach (var p in new MonoBehaviour[] { petPanel, unlockPopup, fieldInfo, replacementPopup, messagePopup })
                if (p != null) p.gameObject.SetActive(false);

            var errors = farmDatabase.Validate();
            foreach (var e in errors) Debug.LogWarning("[Farm] 농장 데이터 확인 필요: " + e);

            Context = new FarmContext(save, new PlayerPrefsFarmSaveStore(), farmDatabase, database);
            production.Bind(Context);
            placement.EnsureFirstVisit(Context);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (grantTestPets) GrantTestPets();
#endif
            pageController.Build(farmDatabase.GetPagesSorted());
            statusLayer.Build(pageController.Pages.Take(pageController.PageCount));

            pageController.FieldTapped += OnFieldTapped;
            pageController.PageChanged += _ => RenderAll();
            Context.Changed += RenderAll;
            production.ReadyChanged += RenderAll;
            unlockPopup.UnlockRequested += OnUnlockRequested;
            fieldInfo.SeedChosen += OnSeedChosen;
            fieldInfo.CollectRequested += id => Collect(id);
            fieldInfo.CancelSeedRequested += OnCancelSeed;
            fieldInfo.PlacePetRequested += _ => OpenPetPanel();
            petPanel.PlaceRequested += BeginPlacement;
            petPanel.RemoveRequested += OnRemovePet;
            petPanel.PetManagementRequested += OnPetManagement;
            hud.AutoToggleButton.onClick.AddListener(OnToggleAuto);
            hud.CollectAllButton.onClick.AddListener(() => Collect(null));
            hud.PlacementCancelButton.onClick.AddListener(CancelPlacement);
            if (hud.InfoButton != null) hud.InfoButton.onClick.AddListener(ShowFarmHelp);
            if (hud.HarvestDetailButton != null) hud.HarvestDetailButton.onClick.AddListener(ShowHarvestDetail);

            if (PetManagementBridge.TryConsumeReturn(out var back))
            {
                pageController.GoTo(back.pageIndex, false);
                OpenPetPanel(back.selectedPetId);
            }
            RenderAll();
        }

        private void OnEnable() { if (save != null) save.DataChanged += OnDataChanged; }
        private void OnDisable() { if (save != null) save.DataChanged -= OnDataChanged; }

        private void Update()
        {
            uiTimer += Time.unscaledDeltaTime;
            if (uiTimer < 1f) return;
            uiTimer = 0f;
            RenderWorld(); // 남은 시간·성장 단계 갱신
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void GrantTestPets()
        {
            var missing = testPetIds.Where(id => farmDatabase.GetPet(id) != null && Context.OwnedPets.All(p => p.petId != id)).ToList();
            if (missing.Count == 0) return;
            Context.Commit(() =>
            {
                foreach (var id in missing) Context.GrantPet(id);
                return true;
            });
        }
#endif

        // ---------------------------------------------------------------- 그리기
        public void RenderAll()
        {
            RenderWorld();
            var page = pageController.CurrentPage;
            hud.Render(Context, page != null && page.Data != null ? page.Data.DisplayName : "", pageController.CurrentIndex, pageController.PageCount);
            if (petPanel.IsOpen) petPanel.Refresh(petPanel.SelectedPetId);
            if (fieldInfo.IsOpen) fieldInfo.Refresh();
            if (seedWarehouse.IsOpen) seedWarehouse.Refresh(save.Data, database);
        }

        private void RenderWorld()
        {
            for (int i = 0; i < pageController.PageCount; i++) pageController.Pages[i].RenderFields(Context);
            statusLayer.Render(Context, unlock);
            UpdateHighlights();
        }

        private void UpdateHighlights()
        {
            bool placing = PlacingPetId != null;
            for (int i = 0; i < pageController.PageCount; i++)
                foreach (var f in pageController.Pages[i].Fields)
                {
                    var s = Context.Field(f.FieldId);
                    bool can = placing && s != null && s.unlocked && s.petInstanceId != PlacingPetId;
                    if (f.Highlighted != can) f.SetHighlight(can);
                }
        }

        // ---------------------------------------------------------------- 밭 누르기
        private void OnFieldTapped(FarmFieldView view)
        {
            var f = Context.Field(view.FieldId);
            if (f == null) return;
            if (PlacingPetId != null) { TryPlaceOn(view.FieldId); return; }
            if (!f.unlocked) unlockPopup.Open(Context, unlock, view.FieldId);
            else fieldInfo.Open(Context, view.FieldId);
        }

        /// <summary>테스트·외부 호출용: 밭을 누른 것과 같게 처리.</summary>
        public void TapField(string fieldId)
        {
            var view = pageController.Pages.Take(pageController.PageCount).SelectMany(p => p.Fields).FirstOrDefault(v => v.FieldId == fieldId);
            if (view != null) OnFieldTapped(view);
        }

        private void OnUnlockRequested(string fieldId)
        {
            var r = unlock.TryUnlock(Context, fieldId);
            if (r == FieldUnlockResult.Success) return;
            unlock.Check(Context, fieldId, out _, out string reason);
            ShowMessage("해금할 수 없어요", r == FieldUnlockResult.SaveFailed ? Context.LastError : reason);
        }

        private void OnSeedChosen(string fieldId, string seedId)
        {
            var r = placement.PlaceSeed(Context, fieldId, seedId);
            if (r != PlacementResult.Success) ShowMessage("씨앗을 놓을 수 없어요", Describe(r));
        }

        private void OnCancelSeed(string fieldId)
        {
            var f = Context.Field(fieldId);
            var state = FarmProductionService.EffectiveState(Context, f);
            string msg = state == FieldState.Growing ? "재배를 취소할까요?\n씨앗 1개를 돌려받아요." : "예약한 씨앗을 빼고 돌려받을까요?";
            replacementPopup.Show("재배 취소", msg, "취소하기", "닫기", () =>
            {
                var r = placement.CancelSeed(Context, fieldId);
                if (r != PlacementResult.Success) ShowMessage("취소할 수 없어요", Describe(r));
            });
        }

        // ---------------------------------------------------------------- 수령
        public CollectResult Collect(string onlyFieldId)
        {
            var r = production.CollectAll(Context, onlyFieldId);
            if (!r.saved && FarmProductionService.CollectableFieldCount(Context) > 0)
            {
                ShowMessage("수령 실패", Context.LastError ?? "저장에 실패했어요.");
                return r;
            }
            if (!r.saved) return r;
            if (fieldInfo.IsOpen) fieldInfo.Close();
            var entries = r.gained.Select(g =>
            {
                var seed = database.Find(g.seedId);
                string name = seed != null ? seed.DisplayName.Replace(" 씨앗", "") : g.cropId;
                var icon = seed != null ? (seed.CropIcon != null ? seed.CropIcon : seed.Icon) : null;
                return new AcquisitionPopup.Entry(g.cropId, name, icon, g.amount);
            }).ToList();
            // 수확 경험치 (노션 3-5): 펫 그림 카드에 "쑤 경험치 ×30"처럼 함께 보여 준다.
            foreach (var g in r.petExp)
            {
                var pet = Context.GetPet(g.petInstanceId);
                var info = Context.PetInfo(pet);
                entries.Add(new AcquisitionPopup.Entry("exp_" + g.petInstanceId, $"{Context.PetName(pet)} 경험치", info?.Portrait, g.amount));
            }
            if (entries.Count > 0 && acquisitionPopup != null) acquisitionPopup.Show(entries);
            if (r.autoStoppedFieldIds.Count > 0)
            {
                string names = string.Join(", ", r.autoStoppedFieldIds.Select(FieldLabel));
                if (acquisitionPopup != null && acquisitionPopup.IsOpen)
                {
                    void OnClosed() { acquisitionPopup.Closed -= OnClosed; ShowMessage("자동 재배 중단", $"씨앗이 부족해서 자동 재배를 멈췄어요.\n{names}"); }
                    acquisitionPopup.Closed += OnClosed;
                }
                else ShowMessage("자동 재배 중단", $"씨앗이 부족해서 자동 재배를 멈췄어요.\n{names}");
            }
            return r;
        }

        private void OnToggleAuto() => production.SetAutoCultivation(Context, !Context.Farm.autoCultivation);

        // ---------------------------------------------------------------- 펫 배치
        public void OpenPetPanel(string selectPetId = null)
        {
            CancelPlacement();
            petPanel.Open(Context, selectPetId);
        }

        /// <summary>펫 배치창의 '배치': 창을 닫고 배치 모드로 (배치 가능한 밭 강조, 페이지 이동 가능).</summary>
        public void BeginPlacement(string petInstanceId)
        {
            var pet = Context.GetPet(petInstanceId);
            if (pet == null) return;
            if (FarmContext.IsAssignedElsewhere(pet)) { ShowMessage("배치할 수 없어요", Describe(PlacementResult.AssignedElsewhere)); return; }
            PlacingPetId = petInstanceId;
            petPanel.Close();
            hud.SetPlacementMode(true, Context.PetName(pet));
            UpdateHighlights();
        }

        public void CancelPlacement()
        {
            if (PlacingPetId == null) return;
            PlacingPetId = null;
            hud.SetPlacementMode(false, null);
            UpdateHighlights();
        }

        private void TryPlaceOn(string fieldId)
        {
            string petId = PlacingPetId;
            var check = placement.CheckPet(Context, petId, fieldId, out var occupied);
            switch (check)
            {
                case PlacementResult.Success:
                    Finish(placement.PlacePet(Context, petId, fieldId, false));
                    break;
                case PlacementResult.Occupied:
                    var other = Context.GetPet(occupied.petInstanceId);
                    string otherName = Context.PetName(other);
                    string newName = Context.PetName(Context.GetPet(petId)) ?? petId;
                    bool growing = FarmProductionService.EffectiveState(Context, occupied) == FieldState.Growing;
                    string msg = $"{FieldLabel(fieldId)}에 있는 {otherName}을(를) {newName}(으)로 바꿀까요?\n{otherName}은(는) 대기 상태가 돼요."
                                 + (growing ? "\n재배 중인 작물은 취소되고 씨앗 1개를 돌려받아요." : "");
                    replacementPopup.Show("펫 교체", msg, "교체", "취소", () => Finish(placement.PlacePet(Context, petId, fieldId, true)));
                    break;
                case PlacementResult.AlreadyHere:
                    CancelPlacement();
                    break;
                default:
                    ShowMessage("배치할 수 없어요", Describe(check));
                    break;
            }

            void Finish(PlacementResult r)
            {
                if (r == PlacementResult.Success) CancelPlacement();
                else ShowMessage("배치할 수 없어요", Describe(r));
            }
        }

        private void OnRemovePet(string petInstanceId)
        {
            var f = Context.Farm.FindByPet(petInstanceId);
            if (f == null) return;
            bool growing = FarmProductionService.EffectiveState(Context, f) == FieldState.Growing;
            string name = Context.PetName(Context.GetPet(petInstanceId)) ?? petInstanceId;
            string msg = $"{name}을(를) {FieldLabel(f.fieldId)}에서 배치 해제할까요?" + (growing ? "\n재배 중인 작물은 취소되고 씨앗 1개를 돌려받아요." : "");
            replacementPopup.Show("배치 해제", msg, "해제", "취소", () =>
            {
                var r = placement.RemovePet(Context, petInstanceId);
                if (r != PlacementResult.Success) ShowMessage("해제할 수 없어요", Describe(r));
            });
        }

        private void OnPetManagement(string selectedPetId)
        {
            if (!petManagement.TryOpen(pageController.CurrentIndex, selectedPetId, out string title, out string message))
                ShowMessage(title, message);
        }

        // ---------------------------------------------------------------- 안내
        [Header("도움말")]
        [TextArea(3, 8)]
        [SerializeField] private string helpText =
            "· 잠긴 밭을 눌러 코인으로 해금해요.\n· 해금한 밭 한 칸에 펫 한 마리를 배치할 수 있어요.\n" +
            "· 빈 밭의 + 를 눌러 씨앗을 심으면 시간이 지나 수확할 수 있어요.\n· 일괄 수령은 모든 페이지의 수확물을 한 번에 받아요.\n" +
            "· 좌우 버튼이나 화면을 밀어서 다른 농장 페이지로 이동해요.";

        public void ShowFarmHelp() => ShowMessage("펫 농장 안내", helpText);

        /// <summary>수확물 미리보기 '>' : 페이지별로 받을 수확물을 보여 준다.</summary>
        public void ShowHarvestDetail()
        {
            var lines = new List<string>();
            for (int i = 0; i < pageController.PageCount; i++)
            {
                var page = pageController.Pages[i];
                var parts = page.Fields.Select(f => Context.Field(f.FieldId))
                    .Where(f => f != null && FarmProductionService.IsReady(Context, f))
                    .GroupBy(f => f.yieldCropId)
                    .Select(g =>
                    {
                        var seed = database.Find(g.First().seedId);
                        string n = seed != null ? seed.DisplayName.Replace(" 씨앗", "") : g.Key;
                        return $"{n} ×{g.Sum(f => f.yieldAmount)}";
                    }).ToList();
                if (parts.Count > 0) lines.Add($"{i + 1}페이지 ({page.Data?.DisplayName}) : {string.Join(", ", parts)}");
            }
            ShowMessage("수령 가능한 수확물", lines.Count == 0 ? "아직 받을 수확물이 없어요." : string.Join("\n", lines));
        }

        // ---------------------------------------------------------------- 공통
        public void ShowMessage(string title, string message) => messagePopup.Show(title, message, "확인", null, null);

        private string FieldLabel(string fieldId)
        {
            if (!Context.Db.TryGetField(fieldId, out var page, out var def)) return fieldId;
            return $"{Context.Db.GetPageIndex(page.PageId) + 1}페이지 {def.displayName}";
        }

        private string Describe(PlacementResult r) => r switch
        {
            PlacementResult.Locked => "잠긴 밭이에요. 먼저 해금해 주세요.",
            PlacementResult.AssignedElsewhere => "레스토랑에 배치된 펫이라 농장에 놓을 수 없어요.",
            PlacementResult.UnknownPet => "가지고 있지 않은 펫이에요.",
            PlacementResult.SeedNotOwned => "씨앗이 없어요. 씨앗 상점에서 사 주세요.",
            PlacementResult.FieldBusy => "이미 작물이 있는 밭이에요.",
            PlacementResult.SaveFailed => Context.LastError ?? "저장에 실패했어요.",
            _ => r.ToString(),
        };

        // ---------- Inspector onClick ----------
        /// <summary>오른쪽 아래 '씨앗 창고' 버튼.</summary>
        public void OnClickSeedWarehouse() { CancelPlacement(); seedWarehouse.Open(save.Data, database); }

        /// <summary>'펫 배치' 버튼.</summary>
        public void OnClickPetPlacement() => OpenPetPanel();

        /// <summary>오른쪽 위 닫기 버튼: 로비로 돌아간다.</summary>
        public void OnClickClose()
        {
            GameSession.RequestLobbyOnNextEntry();
            SceneManager.LoadScene(entrySceneName);
        }

        private void OnDataChanged(SaveData data) => RenderAll();
    }
}
