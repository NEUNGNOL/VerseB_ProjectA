# M4 펫 농장 (페이지형 농장 · 밭 해금 · 펫 배치)

농장 화면을 가로로 넘기는 여러 페이지로 바꾸고, 밭 해금·펫 배치·재배·일괄 수령을 하나의 농장 시스템으로 묶었습니다.
모든 파일은 `Assets/_Project/Farm/` 안에 있고, M1·M2 파일은 건드리지 않았습니다.

---

## 1. 한눈에 보기

| 항목 | 내용 |
|---|---|
| 씬 | `Scenes/Farm.unity` |
| 농장 데이터 | `Data/Farm/FarmDatabase.asset` (페이지·펫 목록, 튜토리얼 펫) |
| 페이지 데이터 | `Data/Farm/Pages/FarmPage_01.asset`, `FarmPage_02.asset` |
| 농장 펫 정보 | `Data/Farm/Pets/farmpet_*.asset` (속성·희귀도·농사 기술도·특기 작물…) |
| 저장 | 메인 저장(코인·인벤토리·펫)은 기존 SaveData, 밭 상태는 `ProjectA.Farm.Slot0` (PlayerPrefs) |
| 테스트 | EditMode `Tests/EditMode/FarmPageSystemTests.cs` |

### 씬 구조

```
Farm.unity
├─ Main Camera            (FarmCameraFit: 위·아래 HUD 자리 비우고 농장 맞춤)
├─ Background
├─ FarmPageContainer      ← 페이지가 가로로 나란히 놓이고, 이 묶음 전체가 슬라이드
│   ├─ FarmPage_01        (FarmPageView)
│   │   ├─ IsometricGrid
│   │   │   ├─ FarmTerrain (TerrainBase, GroundTilemap)
│   │   │   └─ Fields      (밭 9개, FarmField + FarmFieldView)
│   │   ├─ Decorations     (Decor_Page01 — 지금은 비어 있음)
│   │   └─ PetInstances    (배치된 펫만 실행 중에 생성)
│   └─ FarmPage_02
├─ FarmCanvas
│   ├─ FarmInputArea           (화면 전체 투명 입력: 탭 = 밭 클릭, 드래그 = 페이지 이동)
│   ├─ FieldStatusUIContainer  (밭 위 자물쇠·+·남은 시간·수확 표시)
│   ├─ FarmHUD                 (고정 HUD, 페이지마다 복제되지 않음)
│   │   ├─ FarmTitle, InfoButton (왼쪽 위) · GoldDisplay, CloseButton (오른쪽 위)
│   │   ├─ PreviousPageButton, NextPageButton (양옆 가운데)
│   │   ├─ AutoCultivationToggle, HarvestPreview (+HarvestDetailButton) (왼쪽 아래)
│   │   ├─ PageName (어두운 둥근 판 + "1 / 2"), PageIndicator (판 위쪽 점) (가운데 아래)
│   │   ├─ CollectAllButton (+CollectBadge), SeedWarehouseButton, PetPlacementButton (오른쪽 아래 원형 버튼)
│   │   └─ PlacementModeBar    (배치 모드일 때만 보임)
│   ├─ SeedWarehousePanel
│   ├─ PetPlacementPanel       (TitleArea 배너 · CloseButton · PetManagementButton(왼쪽 아래)
│   │                           Window: ElementFilter · RarityFilter · PlaceableOnlyToggle
│   │                                   OwnedPetList(5×3 카드, 페이지 넘김) · PetDetailPanel)
│   ├─ FieldUnlockPopup, FieldInfoPopup
│   ├─ PetReplacementPopup, FarmMessagePopup, AcquisitionPopup
├─ FarmSystems              (FarmSceneController)
│   ├─ FarmPageController, FarmProductionService
│   ├─ FarmPlacementService, FarmUnlockService, PetManagementLink
└─ EventSystem
```

### 동작 규칙 요약

- **펫 수 제한**: 해금된 밭 1칸당 펫 1마리 (예전 3마리 제한 없음). 잠긴 밭에는 배치 불가, 같은 펫 중복 배치 불가, 레스토랑에 배치된 펫은 농장 배치 불가.
- **첫 방문**: 튜토리얼 펫 `pet_mochi`(모찌)만 1페이지 첫 해금 밭에 한 번 자동 배치. 다른 펫은 플레이어가 배치해야만 나타남.
- **재배는 시각 기준**: 페이지를 넘기거나 씬을 나가도 계속 자람. 보고 있지 않은 페이지도 같음.
- **모두 받기**: 모든 페이지의 수확물을 한 번에 받아 재료 인벤토리로. 자동 재배 ON이면 같은 씨앗으로 다시 심고, 씨앗이 없는 밭만 멈춤.
- **배치 이동·해제**: 재배 중인 펫을 옮기거나 빼면 재배가 취소되고 씨앗 1개를 돌려받음 (확인 팝업에서 안내).
- **효율**: 밭에는 속성이 없음. 작물 속성과 펫 속성이 같으면 시간 ×0.8, 농사 기술도 1당 2% 단축, 선호 작업이 농사면 ×0.9, 비선호면 ×1.2, 특기 작물이면 수확 +1 (`FarmDatabase > Balance`에서 조절).

---

## 2. 농장 페이지 추가 방법

코드 수정 없이 데이터만으로 추가할 수 있습니다.

1. **페이지 데이터 만들기**
   - `Data/Farm/Pages/FarmPage_02.asset`을 복제(Ctrl+D)해서 `FarmPage_03.asset`으로 이름 변경.
   - 또는 Project 창 우클릭 → `Create > ProjectA > Farm > Farm Page`.
2. **페이지 값 입력** (Inspector)
   | 필드 | 설명 |
   |---|---|
   | Page Id | 고유 ID (예: `farm_page_03`). 저장 데이터와 연결되니 한 번 정하면 바꾸지 마세요. |
   | Display Name | 펫 배치창 "농장 페이지" 줄에 보이는 이름 (예: `과수원`). HUD에는 `1 / 2 페이지`처럼 번호로 표시 (FarmHud `Page Format`) |
   | Display Order | 페이지 순서 (작을수록 왼쪽) |
   | Terrain Sprite | 페이지 지형 이미지 (비우면 FarmPage 프리팹의 기본 지형) |
   | Decorations Prefab | 장식 묶음 프리팹 (`Prefabs/Farm/Decor_Page01`을 복제해서 수정). 기본 페이지는 장식 없이 빈 프리팹 |
   | Fields | 밭 목록 (아래 3장 참고) |
3. **데이터베이스에 등록**: `Data/Farm/FarmDatabase.asset` → `Pages` 목록에 새 페이지를 추가.
4. **끝.** 실행하면 `FarmPageController`가 씬에 없는 페이지를 `Prefabs/Farm/FarmPage.prefab`으로 자동 생성하고, 페이지 표시 점·화살표 버튼도 페이지 수에 맞춰 바뀝니다.
   - 씬에 미리 놓아 두고 편집하고 싶으면 `FarmPageContainer` 아래에 `FarmPage.prefab`을 하나 더 놓고, `FarmPageController > Pages` 목록에 추가하세요. (목록 순서 = Display Order 순서)

> 밭 ID(`fieldId`)는 **모든 페이지를 통틀어 고유**해야 합니다. 중복되면 농장 씬을 실행할 때 콘솔에 `[Farm] 농장 데이터 확인 필요` 경고가 뜨고, EditMode 테스트도 실패합니다.

### 페이지 넘김 설정 (`FarmSystems/FarmPageController`)

| 필드 | 설명 |
|---|---|
| Page Spacing | 페이지 간격 (0 = 카메라 화면 너비 ×1.05 자동) |
| Slide Duration / Slide Curve | 슬라이드 시간과 곡선 |
| Swipe Distance Ratio | 화면 너비 대비 이 비율 이상 끌면 페이지 넘김 (기본 0.12) |
| Flick Speed Ratio | 짧게 빠르게 튕겨도 넘기는 속도 기준 |
| Tap Max Move | 이 픽셀(1080p 기준) 안쪽으로 움직이면 '탭' = 밭 클릭 |
| Swipe Left For Next | 왼쪽으로 밀면 다음 페이지 (끄면 반대 방향) |
| Follow Drag / Edge Resistance | 드래그 중 손가락 따라오기, 첫·마지막 페이지 끝에서 버티는 정도 |
| Keyboard Enabled | PC ← → 키로 이동 |
| Blocking Panels | 이 패널이 열려 있으면 스와이프·키보드 이동을 막음 |

---

## 3. 밭 해금 설정 방법

페이지 데이터(`FarmPage_xx.asset`)의 **Fields** 목록에서 밭마다 설정합니다.

| 필드 | 설명 |
|---|---|
| Field Id | 전체 농장에서 고유한 ID (예: `field_19`). 저장 데이터 키라서 출시 후 변경 금지 |
| Display Name | 팝업·안내에 보이는 이름 (예: `밭 1`) |
| Cell | 아이소메트릭 그리드 칸 위치 (기본 배치: `(1+열×4, 1+행×4)`, 열·행 0~2 → 땅 13×13 가운데에 가장자리 1칸씩) |
| Size | 밭 크기 (칸 수, 기본 3×3) |
| Initially Unlocked | 처음부터 열려 있는지 |
| Unlock Cost | 해금에 드는 코인 |
| Unlock Condition | 추가 조건 (아래) |

**Unlock Condition**

| Rule | 사용하는 값 | 의미 |
|---|---|---|
| None | - | 코인만 있으면 해금 |
| PlayerLevel | Value | 플레이어 숙련도 레벨이 Value 이상 |
| FieldUnlocked | Required Field Id | 지정한 밭이 먼저 해금되어 있어야 함 |

- **가격 바꾸기**: `Data/Farm/Pages/FarmPage_01.asset`(또는 02)을 선택 → Inspector `Fields` → 바꿀 밭을 펼쳐 `Unlock Cost` 숫자만 수정. 코드 수정 없이 다음 실행부터 밭 위 표시·해금 팝업·실제 차감 금액에 모두 반영됩니다 (이미 해금된 밭에는 영향 없음).
- 현재 값은 **임시 값**입니다: 1페이지 밭 1~3 기본 해금, 4~6은 200G, 7~9는 400G / 2페이지 전부 잠김, 줄마다 800·1,200·1,600G.
- 잠긴 밭을 누르면 해금 팝업(밭 정보·필요 코인·보유 코인·부족 사유·해금/취소)이 뜨고, 해금하면 코인 차감과 해금이 한 번에 저장됩니다. 저장에 실패하면 둘 다 원래대로 돌아갑니다.
- 새로 추가한 밭은 다음 실행 때 `Initially Unlocked` 값대로 저장에 추가됩니다. 이미 저장에 있는 밭은 이 값을 바꿔도 기존 저장에 반영되지 않습니다 (테스트할 때는 저장을 지우고 확인).

---

## 4. UI 프레임 및 이미지 교체 방법

코드는 이미지를 바꾸지 않습니다. 실행 중에도 Inspector에서 넣은 이미지·위치·크기를 그대로 씁니다.

### 4-1. UI (Image의 Source Image 교체)

팝업 프리팹은 `Prefabs/Farm/UI/`에 있고, 공통 틀은 모두 같은 구조입니다.

```
<Popup>
├─ Dim                 (뒤 배경 어둡게)
└─ Window
    ├─ PanelBackground (창 배경 — 9-slice)
    ├─ FullFrameImage  (꺼져 있음: 통짜 프레임 이미지를 쓸 때 켜고 Source Image 지정)
    ├─ PanelBorder     (테두리)
    ├─ TitleArea/TitleBackground, TitleText
    └─ 내용…
```

| 바꾸고 싶은 것 | 위치 |
|---|---|
| 팝업 창 배경/테두리 | `<Popup>/Window/PanelBackground`, `PanelBorder` |
| 통짜 프레임 한 장 | `Window/FullFrameImage` 켜기 → Source Image 지정 → PanelBackground·PanelBorder 끄기 |
| 제목 띠 | `Window/TitleArea/TitleBackground` |
| 버튼 | 각 버튼 오브젝트의 Image (예: `UnlockButton`, `PlaceButton`) |
| 펫 관리 버튼 | `PetPlacementPanel/PetManagementButton/ButtonBackground`, `ButtonBackground/Icon`, `LabelBackground` |
| HUD 버튼 | `FarmCanvas/FarmHUD/...` (PetPlacementButton, CollectAllButton, AutoCultivationToggle, 화살표 Icon) |
| 페이지 표시 점 | `PageIndicator` 컴포넌트의 Active/Inactive Sprite·Color·Scale |
| 자동 재배 ON/OFF 모양 | `FarmHUD` 컴포넌트의 Auto On/Off Sprite·Color·Text |
| 밭 위 표시 | `Prefabs/Farm/UI/FieldStatusUI.prefab` (LockIcon, CostBackground, PlusGroup, GrowGroup, ReadyGroup…) |
| 펫 카드 | `Prefabs/Farm/UI/PetSlot.prefab` (Card, Stars, Portrait, ElementIcon, StatusTag, SelectedHighlight, SelectedCheck, EmptyGroup) |
| 펫 배치창 필터 | `PetPlacementPanel/Window/ElementFilter`, `RarityFilter` (TMP Dropdown — 선택지는 실행 시 채워짐), `PlaceableOnlyToggle` |
| 펫 상세 | `PetPlacementPanel/Window/PetDetailPanel/DetailContent/...` (PortraitBase, LevelBar, WorkBox, LocationBox, PlaceButton, RemoveButton) |
| 펫 이름 말풍선 | `Prefabs/Farm/FarmPet.prefab/NameBubble` (9-slice, 글자 길이에 맞춰 늘어남) |
| 밭 작물 여러 포기 | `FarmField.prefab/Crop` 와 자식 `Crop_2~4` (FarmFieldView `Extra Crop Renderers`) |

- 9-slice 이미지는 Sprite Editor에서 Border를 지정하고 Image Type을 `Sliced`로 두면 크기를 바꿔도 모서리가 늘어나지 않습니다.
- 위치·크기는 RectTransform에서 바로 바꾸면 됩니다. 프리팹에서 바꾸면 씬에 있는 것도 같이 바뀝니다.

### 4-2. 월드 (SpriteRenderer / 타일)

| 바꾸고 싶은 것 | 위치 |
|---|---|
| 페이지 지형 | 페이지 데이터 `Terrain Sprite` (페이지별) 또는 `FarmPage.prefab/IsometricGrid/FarmTerrain/TerrainBase` (공통) |
| 밭 흙 타일 | `Art/Tiles/farm_plot_tile.asset`의 Sprite (`FarmField.prefab` → FarmField `Field Tile`). 이어 붙여도 이음새가 없는 이미지여야 모든 밭 모양이 같게 보입니다 |
| 잠긴 밭 / 배치 가능 강조 | `Art/Tiles/farm_field_locked_tile.asset` (흙 위에 덮는 반투명 어두운 막이라 밭 모양은 열린 밭과 같음), `farm_field_highlight_tile.asset` (강조 색·깜빡임은 `FarmField.prefab`의 FarmFieldView) |
| 작물 성장 단계 기본 이미지 | `FarmField.prefab` → FarmFieldView `Default Growth Sprites` (씨앗 데이터에 단계 이미지가 있으면 그것을 우선 사용) |
| 펫이 밭에 서는 위치 | `FarmField.prefab` → FarmFieldView `Pet Offset` (또는 `PetAnchor` 자식 위치) |
| 펫 농장 이미지·초상화 | `Data/Farm/Pets/farmpet_*.asset`의 `Farm Sprite`, `Portrait` |
| 장식 | 기본은 없음. 넣으려면 `Prefabs/Farm/Decor_Page01/02.prefab` 안에 SpriteRenderer + FarmGridObject(`Cell`로 그리드 칸에 맞춤)를 추가 |
| 농장이 화면에 보이는 크기 | Main Camera → FarmCameraFit `Fit Area`(지형 범위), `Reserved Top/Bottom`(위·아래 HUD 자리) |

> 지금 들어 있는 아이콘·펫·작물 이미지는 모두 **임시 이미지**(`Art/Placeholder/`)입니다. 같은 이름으로 덮어쓰거나, 위 위치에서 다른 이미지로 바꾸면 됩니다.

---

## 5. 펫 관리 연결 (아직 씬 없음)

- 펫 배치창 왼쪽 아래(창 틀 바깥)의 **펫 관리** 버튼은 `FarmSystems/PetManagementLink`의 `Pet Management Scene` 이름으로 이동합니다.
- 지금은 비어 있어서 "준비 중" 안내 팝업만 뜹니다. 펫 관리 씬이 생기면:
  1. 씬을 Build Settings에 추가
  2. `PetManagementLink > Pet Management Scene`에 씬 이름 입력
  3. 펫 관리 씬에서 돌아갈 때 `PetManagementBridge.ReturnToFarm(선택한 펫 ID)` 호출 → 농장이 보던 페이지와 선택한 펫을 되살려 배치창을 다시 엽니다.
- 레벨업 등 펫 육성 기능은 이번 범위가 아닙니다.

---

## 6. 테스트용 설정 (출시 전 확인)

`FarmSystems/FarmSceneController`의 **테스트** 항목은 에디터·개발 빌드에서만 동작합니다.

- `Grant Test Pets` / `Test Pet Ids`: 펫 획득 기능이 없어서 배치 테스트용 펫 4마리를 지급합니다.
- `Test Gold`: 테스트 펫을 처음 지급할 때 해금 테스트용 코인(10,000)을 같이 줍니다.
- 펫 획득 기능이 생기면 `Grant Test Pets`를 끄세요.

---

## 7. 확인한 내용

- EditMode 테스트 50개 통과 (M3 38개 + M4 12개: 실제 농장 데이터 검사, 페이지 데이터 정렬·ID 고유, 첫 방문 모찌 1회, 해금 칸 수만큼 배치, 1밭 1펫·교체·이동, 잠긴 밭·레스토랑 펫 거부, 해금 비용·조건·저장 유지, 재배 중 해제 시 씨앗 반환, 효율 계산, 여러 페이지 일괄 수령·자동 재배·중단, 저장 실패 되돌리기)
- Play Mode 자동 검사 63항목 통과: 페이지 2개·밭 9개씩, 페이지 표시 "1 / 2", i 안내 팝업, 펫 필터(속성·희귀도·배치 가능만), 일괄 수령 ! 표시, 화살표·스와이프·짧은 탭 구분, 끝 페이지 넘김 막기, 팝업 중 스와이프 막기, 해금, 펫 배치 모드(페이지 이동 중 유지·잠긴 밭 거부·교체 팝업·취소), 여러 페이지 일괄 수령과 자동 재배, 펫 관리 안내, 씬 다시 열기 후 상태 유지
- 키보드 ← → 이동은 Play Mode 자동 검사에서 키 입력을 흉내 낼 수 없어 **직접 눌러 확인이 필요**합니다. 모바일 실제 터치와 WebGL 빌드도 아직 확인하지 않았습니다.
