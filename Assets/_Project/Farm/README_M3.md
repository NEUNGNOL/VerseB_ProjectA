# M3 씨앗 상점 · 농장 가이드

로비의 **씨앗 상점**에서 여러 씨앗을 골라 골드로 한 번에 사고(획득 팝업), 산 씨앗을 **농장 씬의 씨앗 창고**에서 확인하는 데까지가 M3 범위입니다.
농장 씬은 2D 아이소메트릭 농장(지형·밭·장식·튜토리얼 펫 모찌)의 **화면 배치까지만** 있습니다.
씨앗 심기, 성장, 수확, 펫 배치, 자동 농사, 속성 궁합 같은 기능은 아직 없습니다. 지금 이미지와 씨앗 수치는 모두 **임시**입니다.

- 기준 해상도: **1920 × 1080** (가로 화면, Canvas Scaler Match 0.5)
- 폴더: `Assets/_Project/Farm/`

```
Farm/
├── Art/Placeholder/   임시 이미지 (상점: shop_/npc_/ui_, 농장: farm_/ui_) → 실제 이미지로 교체할 대상
├── Art/Tiles/         농장 타일 에셋 (바닥, 밭)
├── Data/              SeedDatabase.asset (씨앗 목록), Seeds/seed_*.asset (씨앗 1종 = 파일 1개), ElementIconSet.asset (속성 아이콘)
├── Editor/            SeedDatabase 검사 화면, 메뉴
├── Prefabs/SeedShop/  씨앗 상점 프리팹 (복수 구매 팝업 MultiPurchasePanel, 목록 한 줄 SelectedSeedPurchaseItem 포함)
├── Prefabs/Common/    AcquisitionPopup (획득 팝업), AcquisitionItemCard (획득 카드) — 다른 획득 화면에도 재사용
├── Prefabs/           SeedWarehousePanel (씨앗 창고), SeedWarehouseItem (창고 슬롯)
├── Scenes/Farm.unity  농장 씬
├── Scripts/           Data / Shop / UI (획득 팝업) / Farm (씨앗 창고) / World (아이소메트릭 농장)
└── Tests/EditMode/    자동 테스트
```

---

## 1. 이미지 담당자용

### 1-1. 화면 구조와 레이어 순서

씨앗 상점은 **배경 한 장 위에 레이어가 겹치는 구조**입니다. 화면을 나누는 구분선이나 영역별 배경은 없습니다.
Hierarchy에서 **위에 있을수록 뒤에** 그려집니다.

```
SeedShopPanel                       ← 상점 전체 (Prefabs/SeedShop/SeedShopPanel.prefab)
├── Background                      Layer 0  전체 배경 (화면 끝까지)
│   └── BackgroundImage
├── NPCCharacter                    Layer 1  NPC (ShopNPC.prefab)
│   └── CharacterImage
└── SafeArea                        (노치·홈 바를 피하는 영역)
    ├── SeedSelectionPanel          Layer 2  왼쪽 씨앗 선택창 (SeedSelectionPanel.prefab)
    ├── MultiPurchasePanel          Layer 3  오른쪽 아래 복수 구매 팝업 (MultiPurchasePanel.prefab, 선택한 씨앗이 없으면 숨김)
    └── Header                      Layer 4  보유 골드 + 닫기(X)
        ├── GoldDisplay
        └── CloseButton
└── AcquisitionPopup                Layer 5  구매 완료 획득 팝업 (Prefabs/Common/AcquisitionPopup.prefab, 평소 꺼짐)
```

- 순서를 바꾸면 겹치는 순서가 바뀝니다. **복수 구매 팝업(MultiPurchasePanel)은 반드시 NPCCharacter보다 아래 줄**에 있어야 캐릭터 위에 겹쳐집니다.
- **AcquisitionPopup은 항상 맨 아래 줄(맨 앞)** 에 두세요. 화면 전체를 덮어 뒤쪽 버튼 클릭을 막습니다.
- Background와 NPCCharacter는 화면 끝까지 그려지도록 SafeArea **밖**에 있습니다. 버튼이 있는 레이어는 SafeArea **안**에 있습니다.
- 배경, 캐릭터, 장식 이미지는 **Raycast Target을 꺼 두었습니다.** 새 이미지를 넣어도 이 값은 꺼진 채로 두세요. 켜면 뒤쪽 버튼이 눌리지 않을 수 있습니다.

### 1-2. 교체할 이미지 목록

교체는 모두 **Inspector에서 Image의 Source Image(Sprite)만 바꾸면** 됩니다. 스크립트는 고치지 않아도 됩니다.

| 이미지 | 프리팹 | Hierarchy 위치 | 1920×1080 기준 크기 | 권장 제작 크기·비율 | 투명 | 9-Slice |
|---|---|---|---|---|---|---|
| 상점 전체 배경 | SeedShopPanel | `Background/BackgroundImage` | 화면 전체 | 2560×1440 (16:9) | X | X |
| NPC 캐릭터 | ShopNPC | `NPCCharacter/CharacterImage` | 높이 약 1004, 폭은 원본 비율 | 세로형, 높이 1600 이상 (예: 960×1800) | **O** | X |
| 씨앗 선택창 배경 | SeedSelectionPanel | `PanelBackground` (+ 테두리 `PanelOutline`) | 832×1016 | 9-Slice용 작은 이미지 (예: 128×128) | 반투명 가능 | **O** |
| 복수 구매 팝업 배경 | MultiPurchasePanel | `PanelBackground` (+ 테두리 `PanelBorder`, 전체 프레임 `FrameImage`) | 너비 640, 높이 약 390~654 (선택 수에 따라 자동) | 9-Slice용 (예: 128×128) | 반투명 가능 | **O** |
| 상품 카드 배경 | SeedItemCard | `CardBackground` (+ `CardOutline`) | 약 185×257 (화면 비율에 따라 자동) | 9-Slice용 (예: 96×128) | 선택 | **O** |
| 상품 선택 강조 | SeedItemCard | `SelectedBorder` | 카드보다 사방 5 크게 | 9-Slice 테두리 (예: 48×48, 선 4px) | **O** | **O** |
| 선택 체크 아이콘 | SeedItemCard | `CheckIcon` (배경 원) / `CheckIcon/CheckMark` (체크) | 52×52 | 128×128 (1:1) | **O** | X |
| 잠금 아이콘 | SeedItemCard | `LockIcon/LockSymbol` (뒤 어둡게: `LockIcon`) | 64×64 | 128×128 (1:1) | **O** | X |
| 구매 불가 표시 | SeedItemCard | `UnavailableMark` | 카드 전체 | 9-Slice 또는 단색 | 반투명 | 선택 |
| 씨앗별 아이콘 | **씨앗 데이터** (아래 2-2) | 카드 `SeedIcon`, 구매 목록 `SeedIcon`, 획득 카드 `ItemIcon`, 창고 `SeedIcon` | 카드 약 133×131 / 목록 92×92 / 획득 144×144 | 256×256 (1:1) | **O** | X |
| 공통 버튼 | ShopButton | 루트 Image (글자는 `Label`) | 버튼마다 다름 (56~260) | 9-Slice (예: 96×96) | 선택 | **O** |
| 일괄 구매 버튼 | MultiPurchasePanel | `Footer/PurchaseButton` (글자 `Label`) | 608×84 | 9-Slice | 선택 | **O** |
| 구매 목록 한 줄 배경 | SelectedSeedPurchaseItem | `SlotBackground` (+ `SlotFrame`, 아이콘 칸 `IconBackground`) | 약 578×124 | 9-Slice | 선택 | **O** |
| 선택 해제 / 전체 해제 버튼 | SelectedSeedPurchaseItem / MultiPurchasePanel | `RemoveButton` / `ClearButton` | 52×52 / 56×56 | 128×128 | **O** | X |
| 수량 버튼 MIN/−/+/MAX | QuantitySelector | `MinButton`, `MinusButton`, `PlusButton`, `MaxButton` | 96·72·72·96 × 60 | 9-Slice | 선택 | **O** |
| 수량 칸 | QuantitySelector | `QuantityBox` | 가변 × 60 | 9-Slice | 선택 | **O** |
| 페이지 화살표 | Pagination | `PreviousButton`, `NextButton` | 96×80 | 96×80 또는 9-Slice | **O** | 선택 |
| 페이지 점 | Pagination | `PageIndicator/DotTemplate` (현재 페이지: Pagination의 `Current Dot Sprite`) | 20×20 | 32×32 | **O** | X |
| 골드 아이콘 | GoldDisplay | `GoldIcon` | 48×48 | 128×128 (1:1) | **O** | X |
| 골드 표시 배경 | GoldDisplay | 루트 Image (+ `Frame`) | 340×84 | 9-Slice | 선택 | **O** |
| 닫기(X) 버튼 | SeedShopPanel | `SafeArea/Header/CloseButton` | 96×96 | 128×128 | **O** | X |

크기는 실제 RectTransform 크기입니다. 화면이 커져도 깨지지 않도록 표의 크기보다 **1.5~2배 크게** 만드는 것을 권장합니다.

### 1-3. Sprite Import 설정

1. 이미지를 `Assets/_Project/Farm/Art/` 아래에 넣습니다. 임시 이미지는 `Art/Placeholder/`에 있습니다.
2. Inspector에서 **Texture Type: Sprite (2D and UI)**, **Sprite Mode: Single**로 둡니다.
3. 투명 배경 이미지는 **Alpha Is Transparency**를 켭니다.
4. UI는 **Generate Mip Maps**를 끕니다.
5. 9-Slice를 쓸 이미지는 **Sprite Editor → Border**에서 모서리 두께를 지정합니다. 그리고 Image 컴포넌트의 **Image Type을 Sliced**로 바꿉니다.
   예: `Art/Placeholder/ui_frame_border.png`는 Border 10px입니다.

### 1-4. 자주 하는 교체

**NPC 캐릭터**
1. `Prefabs/SeedShop/ShopNPC.prefab`을 엽니다.
2. `CharacterImage`의 Source Image에 투명 배경 PNG를 넣습니다.
3. 위치와 크기는 `NPCCharacter`의 Anchor로 정합니다. 기본값은 화면 가로 45~100%, 세로 0~93%입니다.
   `CharacterImage`는 바닥에 붙고 **높이 기준으로 원본 비율을 유지**합니다 (Aspect Ratio Fitter: Height Controls Width).
4. 이미지 비율이 바뀌면 `CharacterImage`의 **Aspect Ratio Fitter → Aspect Ratio**를 `가로 ÷ 세로`로 맞춥니다.
5. 임시 글자 `PlaceholderLabel`은 지우거나 꺼 두세요.
6. 복수 구매 팝업이 떠도 캐릭터 크기와 위치는 바뀌지 않습니다. 팝업은 선택 수에 따라 위로 늘어나지만 최대 높이(기본 3줄, 700)에서 멈추고, 그 뒤로는 목록 안에서 스크롤됩니다.

**전체 배경**
1. `SeedShopPanel.prefab`의 `Background/BackgroundImage`에 넣습니다.
2. 화면 비율이 달라도 빈틈없이 채우도록 **Envelope Parent**로 맞춰집니다. 그래서 화면 비율에 따라 가장자리가 잘릴 수 있습니다. 중요한 그림은 가운데 쪽에 두세요.
3. 이미지 비율이 16:9가 아니면 Aspect Ratio Fitter 값도 바꿔 주세요.
4. 임시 글자 `Background/PlaceholderLabel`은 지우거나 꺼 두세요.

**씨앗 선택창 · 구매 팝업 · 카드 · 버튼**
- 각 프리팹을 열어 표의 위치에 있는 Image를 바꿉니다.
- 같은 프리팹을 모든 곳에서 재사용하므로 **한 번 바꾸면 전체에 적용**됩니다. 예: SeedItemCard를 바꾸면 카드 12장이 모두 바뀌고, ShopButton을 바꾸면 모든 상점 버튼이 바뀝니다.
- 버튼 상태별 이미지(Normal, Highlighted, Pressed, Selected, Disabled)를 쓰려면 Button 컴포넌트의 **Transition을 Sprite Swap**으로 바꾸고 상태별 Sprite를 넣습니다.
- 글자(TextMeshPro)와 이미지는 따로 되어 있습니다. 글자를 이미지에 합쳐 넣지 마세요.

**씨앗 · 작물 이미지**
- 프리팹이 아니라 씨앗 데이터에 넣습니다 (아래 2-2).
- 비워 두면 회색 임시 이미지("ICON")가 표시됩니다.

---

## 2. 기획 담당자용

### 2-1. 새 씨앗 만들기

1. Project 창에서 `Assets/_Project/Farm/Data/Seeds/`를 오른쪽 클릭합니다.
2. **Create → ProjectA → Farm → Seed**를 고릅니다.
3. 파일 이름은 ID와 같게 짓습니다 (예: `seed_garlic`).
4. Inspector에서 값을 채웁니다 (아래 표).
5. `Data/SeedDatabase.asset`을 열고 **Seeds** 목록 끝에 새 씨앗을 끌어다 넣습니다.
6. 끝입니다. 상점 카드와 페이지 수는 자동으로 바뀝니다. 스크립트나 UI는 고치지 않아도 됩니다.

### 2-2. 씨앗 데이터 항목

| 항목 (Inspector) | 설명 | 예 |
|---|---|---|
| Id | **고유 ID**. 저장 데이터가 이 값으로 씨앗을 기억합니다 | `seed_corn` |
| Display Name | 씨앗 이름 | 옥수수 씨앗 |
| Description | 씨앗 설명 (지금 화면에는 표시하지 않음) | |
| Price | 1개 구매 가격 (골드, 0 이상) | 20 |
| Max Per Purchase | 한 번에 살 수 있는 최대 개수 | 99 |
| Is Visible | 상점 노출 여부. 끄면 상점에서 숨겨집니다 | ✔ |
| Display Order | 상점 표시 순서. 작은 숫자가 앞입니다 | 30 |
| Unlock Condition | 해금 조건. `None` = 처음부터 구매 가능, `MasteryLevel` = 플레이어 레벨이 Required Level 이상 | MasteryLevel / 3 |
| Growth Minutes | 성장 시간 (분, 1 이상) | 30 |
| Crop Id | 수확하면 얻는 작물 ID (재료 데이터의 ID) | `ing_corn` |
| Harvest Amount | 수확량 (1 이상) | 2 |
| Crop Element | 작물 속성 (None/불/물/흙/바람). 씨앗 창고 카드에 속성 아이콘으로 표시 | Earth |
| Icon | 씨앗 아이콘 (상점 카드, 구매 목록, 획득 카드, 씨앗 창고) | |
| Crop Icon | 작물 이미지 (농장 연동용) | |
| Growth Stage Sprites | 성장 단계별 이미지. 0번 = 막 심음 → 마지막 = 수확 가능 (농장 연동용) | |

이름, 설명, 가격, 성장 시간, 수확량, 이미지, 해금 조건, 표시 순서는 **언제 바꿔도 됩니다.** 기존 저장 데이터에는 영향이 없습니다.

### 2-3. 판매 중지 / 순서 바꾸기

- **판매 중지:** 씨앗의 **Is Visible을 끕니다.**
  - 상점에서만 사라지고, 이미 산 플레이어의 씨앗은 씨앗 창고에 그대로 남습니다.
  - 씨앗 에셋을 지우거나 목록에서 빼는 것보다 이 방법이 안전합니다.
- **순서 바꾸기:** **Display Order** 숫자를 바꿉니다. 숫자가 같으면 Seeds 목록 순서를 따릅니다.
  - 10, 20, 30처럼 간격을 두면 사이에 끼워 넣기 쉽습니다.

### 2-4. 고유 ID 주의사항 (중요)

- ID는 `seed_영문소문자` 형식으로 짓습니다. 씨앗 창고는 `seed_`로 시작하는 아이템을 씨앗으로 봅니다.
- **한 번 쓴 ID는 바꾸지 마세요.** 바꾸면 그 씨앗을 산 플레이어의 저장 데이터와 연결이 끊어집니다.
- **지운 씨앗의 ID를 다른 씨앗에 다시 쓰지 마세요.**
- 씨앗을 완전히 지워도 저장 데이터는 손상되지 않습니다. 씨앗 창고에 "알 수 없는 씨앗"으로 표시됩니다. 그래도 지우기보다는 Is Visible을 끄는 것을 권장합니다.

### 2-5. 데이터 검사

- `SeedDatabase.asset`을 선택하면 Inspector 맨 위에 검사 결과가 나옵니다.
  - 검사 항목: ID 중복, 빈 ID나 이름, 잘못된 가격·성장 시간·수확량, 빈 작물 ID, 빈 칸
- 메뉴 **ProjectA → Farm → 씨앗 데이터 검사**로 전체를 검사할 수도 있습니다.
- 자동 테스트(`ProjectDatabase_PassesValidation`)도 같은 검사를 합니다.

### 2-6. 지금 들어 있는 임시 데이터

씨앗 16종이 있습니다. 상점에는 15종이 노출되어 2페이지가 됩니다.
- `seed_golden_carrot`은 상점 노출을 꺼 둔 예시입니다.
- 딸기는 Lv.2, 수박은 Lv.3, 블루베리는 Lv.4에서 해금됩니다.

가격과 시간은 **테스트용**이며 최종 기획 값이 아닙니다.

---

## 3. 개발 담당자용

### 3-1. 실행 방법

- **전체 흐름:** `Assets/_Project/Intro/Scenes/Entry.unity` → Play → 타이틀 → (프롤로그·캐릭터 생성) → 로비 → **씨앗 상점** 버튼.
- **농장만:** `Assets/_Project/Farm/Scenes/Farm.unity`를 바로 Play해도 됩니다. 저장 데이터를 직접 불러옵니다. 씨앗 상점은 Entry 씬(로비 → 씨앗 상점)에서 확인합니다.
- **테스트:** Window → General → Test Runner → EditMode → `ProjectA.Farm.Tests.EditMode`.
  - 구매·저장, 페이지 계산, 구매 가능 판정, 데이터 검사, 씨앗 창고 집계·수량 합산을 다룹니다.
- **PlayerPrefs 주의:** 저장 키는 `ProjectA.Save.Slot0`입니다. 같은 Company/Product 이름의 다른 프로젝트와 같은 키를 씁니다. 처음부터 다시 하려면 이 키를 지우세요.

### 3-2. 구조

| 스크립트 | 역할 |
|---|---|
| `Data/SeedData` | 씨앗 Master 데이터 (팀 공통 `MasterDataEntry` 상속: Id, DisplayName, Description) |
| `Data/SeedUnlockCondition` | 해금 조건 (None / MasteryLevel). 저장하지 않고 플레이어 상태로 계산 |
| `Data/SeedDatabase` | 씨앗 목록, `Find(id)`, `GetShopSeeds()` (노출+순서), `Validate()` |
| `Shop/SeedShopRules` | UI 없는 규칙: 페이지 수, 페이지 보정, 최대 구매 수량, 구매 가능 판정(`Check`) |
| `Shop/SeedShopScreen` | 상점 화면(`UIScreen`, `ScreenId.SeedShop`). 장바구니 관리, 재검증, 일괄 구매, 획득 팝업 호출 |
| `Shop/PurchaseCart` | 구매 예정 목록 (씨앗 ID + 수량). 선택 상태는 카드가 아니라 여기에 저장 |
| `Shop/SeedBatchPurchase` | UI 없는 일괄 구매: 전체 검사(`Check`), 전체 가격, MAX 수량, 구매 실행(`Execute`) |
| `Shop/SeedSelectionPanel` | 4×3 그리드. **카드 12장만 만들어 페이지마다 다시 채움** (오브젝트 풀) |
| `Shop/SeedItemCard` | 카드 1장 (이름, 아이콘, 가격, 잠금, 구매 불가, 선택 테두리) |
| `Shop/Pagination`, `Shop/SwipeArea` | 페이지 이동 버튼·점 / 좌우 스와이프(터치·마우스 드래그) |
| `Shop/FitGridCells` | 영역 크기에 맞춰 카드 크기 자동 계산 (4×3, 비율 유지) |
| `Shop/MultiPurchasePanel`, `Shop/SelectedSeedPurchaseItem`, `Shop/QuantitySelector` | 복수 구매 팝업 / 목록 한 줄 / MIN·−·수량·+·MAX |
| `UI/AcquisitionPopup`, `UI/AcquisitionItemCard`, `UI/CenteredFlowLayout` | 획득 팝업 / 획득 카드 / 줄마다 가운데 정렬되는 카드 배치 (아래 5장) |
| `Shop/GoldDisplay` | 보유 골드 표시 |
| `Data/SeedInventory` | 씨앗 보유 목록 읽기 (상점·창고 공용, `Collect`/`GetCount`). Save 데이터를 그대로 읽고 사본을 만들지 않음 |
| `Farm/FarmSceneController` | 농장 씬 시작점 (FarmSystems). 씨앗 창고 열기, 닫기 버튼 → 로비 |
| `Farm/SeedWarehousePanel`, `Farm/SeedWarehouseItem` | 씨앗 창고 팝업 / 슬롯 1칸 (아래 4장) |
| `World/FarmField`, `World/FarmGridObject`, `World/FarmCameraFit` | 밭 영역 / 칸 좌표 배치 / 카메라 맞춤 (아래 4장) |

**페이지 전환**
- `SetSeeds()`로 목록을 받습니다. 현재 페이지가 없어지면 `ClampPage`로 유효한 페이지로 옮깁니다.
- `ShowPage(n)`은 카드 12장에 `n×12`번째부터 데이터를 바인딩합니다. 남는 카드는 숨기고 칸 크기는 고정입니다.
- 1페이지뿐이면 Pagination을 숨깁니다. 첫 페이지와 마지막 페이지에서는 갈 수 없는 쪽 버튼이 꺼집니다.

**구매 흐름 (복수 선택 · 일괄 구매)**
1. 카드 클릭 → `PurchaseCart.Toggle(씨앗 ID)`. 없으면 수량 1로 담고, 있으면 뺍니다. 잠긴 씨앗·판매 중지 씨앗은 담기지 않습니다.
2. 장바구니가 바뀌면 카드 강조·체크, 복수 구매 팝업(목록·종류 수·전체 가격·버튼)을 다시 그립니다. 페이지를 넘겨도 장바구니는 그대로입니다.
3. MAX = (보유 골드 − **다른 씨앗의 구매 예정 금액**) ÷ 개당 가격 (1회 구매 제한 이하, 최소 1).
4. 골드 부족·잠김 등 하나라도 문제가 있으면 일괄 구매 버튼이 꺼지고 안내 문구가 나옵니다. **일부만 사지 않습니다.**
5. 일괄 구매 → 구매 중에는 버튼을 잠가 **연속 클릭해도 한 번만** 처리 → 다시 검사 → `SeedBatchPurchase.Execute`
   - 골드 차감과 모든 씨앗 지급을 데이터에 반영한 뒤 **저장은 한 번**. 저장에 실패하면 골드와 모든 씨앗을 구매 전으로 되돌립니다.
6. 성공 → 골드·카드 갱신 → 획득 팝업(이번 구매 수량) → 장바구니·선택 초기화.
- 일괄 구매 전에 확인 팝업을 한 번 더 띄우려면 SeedShopScreen의 `Confirm Before Purchase`를 켭니다 (기본 꺼짐).
- `Execute`는 `SaveService.DataChanged`를 울리지 않습니다 (M1 `SaveService`를 고치지 않기 위해). 상점 화면은 직접 갱신하고, 로비·농장은 화면을 열 때 다시 읽습니다.

### 3-3. 임시 골드·인벤토리 (팀 공유 필요)

- **골드** = 기존 `SaveData.player.gold` (M1 저장 구조 그대로)
- **씨앗 보유 수량** = `SaveData.inventory.items`의 `ItemStack { itemId = 씨앗 ID, count }`
- **저장 위치** = 로컬 PlayerPrefs `ProjectA.Save.Slot0` (`SaveService` + `LocalSaveStore`)
- **해금 상태** = 저장하지 않고 `player.masteryLevel`로 계산
- **씬 간 공유** = `GameSession.GetOrCreateSave()`. Entry와 Farm이 같은 SaveService를 씁니다.

### 3-4. M1 로비와 연결된 지점

- **진입:** `LobbyScreen.OnClickSeedShop()` → `Router.Show(ScreenId.SeedShop)`
  - Entry 씬 `Screens` 아래 `SeedShopPanel` 인스턴스가 있고, ScreenRouter `screens` 목록에 등록되어 있습니다.
- **종료:** 상점 X → `SeedShopScreen.OnClickClose()` → `Router.Show(ScreenId.Lobby)`
- **농장:** `LobbyScreen.OnClickFarm()` → `Farm` 씬 로드. 농장 오른쪽 위 닫기(X) → `GameSession.RequestLobbyOnNextEntry()` → Entry로 돌아오면 타이틀을 건너뛰고 로비로 갑니다.
- **새 화면 번호:** `ScreenId`는 **항상 뒤에 추가**합니다. 값 번호가 씬에 저장되기 때문입니다.

### 3-5. 팀과 합의가 필요한 것

1. **Master 데이터 통합:** 지금은 `SeedDatabase`가 M3 전용입니다. 팀 공통 `MasterDatabase`에 씨앗 목록을 넣을지, M2의 `Farm.Data.IngredientData`(작물 ID)와 어떻게 연결할지 정해야 합니다.
2. **골드·인벤토리 저장:** 로컬 PlayerPrefs 그대로 갈지, 서버 저장으로 갈지 정해야 합니다. `player.gold`와 `inventory.items`를 공용으로 쓰는 것도 합의가 필요합니다.
3. **해금 조건 종류:** 레벨 외 조건(퀘스트, 날짜 등)이 필요한지 정해야 합니다.
4. **농장 재배:** 밭 상태는 `SaveData.farmPlots` 구조가 이미 있습니다. 씨앗 소비, 성장, 수확은 다음 단계에서 다룹니다.

### 3-6. 브랜치·작업물 관리

- 작업 브랜치: `feature/m3-farm-system` (m1 `feature/m1-intro-system`에서 분기)
  - m1이 develop에 합쳐지기 전까지는 PR에 m1 커밋도 함께 보입니다.
- 팀 규칙:
  - main/develop에 직접 push하지 않습니다.
  - PR은 develop으로 보내고 리뷰를 받습니다.
  - 커밋 하나에는 목적 하나만 담습니다 (`type(scope): 내용`).
  - 강제 push는 하지 않습니다.
- 다른 팀원의 파일이나 공용 파일(ProjectSettings, 공용 프리팹 등)을 고치기 전에는 먼저 공유합니다.
- 프리팹을 고칠 때 `.meta` 파일과 GUID는 유지합니다. 파일을 옮길 때는 Unity 안에서 옮기세요.

---

## 4. 농장 씬 · 씨앗 창고

### 4-1. 화면 구조 (Scenes/Farm.unity)

농장 씬은 2D Sprite로 만든 아이소메트릭 농장이에요. 농장 전체를 이미지 한 장으로 만들지 않았고, 지형, 밭, 나무, 덤불, 오두막, 펫이 모두 따로 된 오브젝트예요.

```
Farm (씬)
├── Main Camera            FarmCameraFit: 화면 비율이 달라도 농장이 다 보이게 맞춤
├── Background             Layer: 전체 배경 (SpriteRenderer, Order -100)
├── FarmWorld
│   ├── IsometricGrid      Grid (Isometric, Cell 1 × 0.5)
│   │   ├── FarmTerrain
│   │   │   ├── TerrainBase      지형 받침·옆면 (Order -20)
│   │   │   └── GroundTilemap    바닥 타일 12×12칸 (Order -10)
│   │   └── FarmFields
│   │       ├── Field_Potato     감자 밭 (field_01, 3×3칸, Order -5)
│   │       ├── Field_02
│   │       └── Field_03
│   ├── Decorations
│   │   ├── Trees / Tree_01…     나무 (Order 0)
│   │   ├── Bushes / Bush_01…    덤불
│   │   └── FarmHouse            오두막
│   └── Pets
│       └── Mochi                흙 슬라임 모찌 (Shadow / Visual / NameLabel)
├── FarmCanvas             UI (1920×1080 기준, Match 0.5)
│   ├── SafeArea
│   │   ├── FarmTitle            왼쪽 위 농장 이름 "펫 농장"
│   │   ├── CloseButton          오른쪽 위 닫기 → 로비
│   │   └── SeedWarehouseButton  오른쪽 아래 씨앗 창고 버튼
│   └── SeedWarehousePanel       씨앗 창고 팝업 (프리팹, 처음엔 꺼짐)
├── FarmSystems            FarmSceneController
└── EventSystem
```

- **겹침 순서:** Sorting Order가 같은 오브젝트(나무, 오두막, 모찌)는 **화면 아래쪽에 있을수록 앞에** 그려져요. 카메라 정렬 축을 (0,1,0)으로 둬서 그래요. 그래서 이미지의 **Pivot은 바닥(발 밑)**에 두세요.
- **격자선:** 기본 화면에는 격자선이 없어요. Scene 뷰에서 Grid를 선택하면 Unity 편집용 격자만 보여요.
- **화면 비율:** 21:9(2560×1080), 2340×1080, 16:9, 4:3(1440×1080)에서 농장 지형이 화면 안에 다 들어오는 것을 확인했어요. 비율에 맞추려고 `Main Camera`의 위치·크기와 `Background`의 크기는 FarmCameraFit이 자동으로 정해요. 다른 오브젝트는 건드리지 않아요.

### 4-2. 이미지 교체 (농장)

| 이미지 | 위치 | 교체 방법 | 권장 |
|---|---|---|---|
| 전체 배경 | `Background` (SpriteRenderer) | Sprite 교체. 화면을 덮도록 자동 확대 (넘치는 곳은 잘림) | 16:9, 2560×1440, Pivot 가운데 |
| 바닥 타일 | `Art/Tiles/farm_ground_tile` (Tile 에셋) | Tile의 Sprite 교체 → 바닥 전체에 적용 | 마름모 256×128 (가로:세로 = 2:1), 투명 배경 |
| 지형 받침·옆면 | `FarmTerrain/TerrainBase` | Sprite 교체. 지금은 12×12칸 크기(가로 12 × 세로 6 유닛 + 두께) | Pivot = 윗면 마름모 가운데 |
| 밭 | `Art/Tiles/farm_field_tile` (Tile 에셋) | Tile의 Sprite 교체 → 모든 밭에 적용 | 256×128 안에 두둑 1칸, 투명 배경 |
| 나무 / 덤불 / 오두막 | `Decorations/...` | 각 SpriteRenderer의 Sprite 교체, Transform으로 크기 조절 | 투명 PNG, Pivot 바닥 가운데 |
| 모찌 | `Pets/Mochi/Visual` | SpriteRenderer의 Sprite 교체. 그림자는 `Shadow`, 이름은 `NameLabel` | 투명 PNG, Pivot 바닥 가운데 |
| 씨앗 창고 버튼 | `FarmCanvas/SafeArea/SeedWarehouseButton` | `ButtonBackground`(원), `Icon`(새싹), `Label`(글자) 각각 교체 | 원 170×170, 아이콘 110×110 |
| 닫기 버튼 | `FarmCanvas/SafeArea/CloseButton` | Image 교체. 임시 글자 `Label`은 꺼도 됨 | 96×96 |

- 임시 이미지의 PPU(Pixels Per Unit)는 1유닛 = 칸 가로 1개 기준이에요. 실제 이미지를 넣을 때 크기가 다르면 **Pixels Per Unit**이나 Transform Scale로 맞추세요.
- 모찌 애니메이션은 `Visual`의 **Animator**에 Animator Controller를 넣으면 돼요 (지금은 비어 있음).

### 4-3. 밭 · 칸 좌표 (기획·개발)

- **밭 위치와 크기:** `Field_xxx`의 **FarmField**에서 바꿔요.
  - `Origin`: 밭이 시작하는 칸
  - `Size`: 칸 수
  - 값을 바꾸면 에디터에서 밭 타일이 바로 다시 칠해져요. 오른쪽 클릭 메뉴 **밭 타일 다시 칠하기**로도 칠할 수 있어요.
- **밭 ID:** `Field Id`(field_01…)는 나중에 저장 데이터가 밭을 찾는 값이라 정한 뒤에는 바꾸지 않아요. 밭에는 속성이 없어요.
- **칸 좌표:**
  - 바닥은 0~11 × 0~11칸이에요. x가 커지면 오른쪽 위, y가 커지면 왼쪽 위로 가요.
  - 나무, 덤불, 오두막, 모찌는 **FarmGridObject**의 `Cell` 값으로 칸에 맞춰 놓여요. 소수 값도 돼서 두 칸 사이에 놓을 수 있어요.
  - `Snap To Grid`를 끄면 Transform으로 자유롭게 옮길 수 있어요.
- **새 밭 추가:** 기존 `Field_xxx`를 복제(Ctrl+D)해서 `FarmFields` 아래에 두고, Field Id·Origin·Size를 바꿔요. 새 밭은 반드시 `IsometricGrid` 아래에 있어야 해요.
- **나중에 쓸 자리:** `FarmField.Cells`, `ContainsCell`, `GetCellCenterWorld`, `CenterWorld`는 작물·펫을 칸에 놓을 때 쓸 수 있어요.

### 4-4. 씨앗 창고 (Prefabs/SeedWarehousePanel, SeedWarehouseItem)

**동작**
- 씨앗 창고 버튼을 누르면 팝업이 열려요. 열 때마다 최신 Save 데이터를 읽어요.
- 구매한 씨앗만 보여요. 같은 씨앗은 한 카드에 수량을 합쳐서 보여 줘요.
- 한 페이지는 4×3 = 12종이고, 12종이 넘으면 페이지가 자동으로 생겨요. 페이지 이동은 `<` `>` 버튼(PC) 또는 좌우 스와이프(모바일)로 해요.
- 보유한 씨앗이 없으면 "보유 중인 씨앗이 없습니다."를 보여 줘요.
- 가격, 골드, 구매·판매·심기 버튼은 없어요 (확인 전용).

**팝업 Hierarchy (SeedWarehousePanel.prefab)**
```
SeedWarehousePanel            SeedWarehousePanel 스크립트
├── Dim                       뒤 화면 어둡게·클릭 막기
└── Window                    가로 1440, 세로 = 화면 높이의 92% (1920×1080에서 약 994)
    ├── PanelBackground       팝업 내부 배경 (9-Slice)
    ├── FullFrameImage        전체 프레임 PNG 자리 (처음엔 꺼짐)
    ├── PanelBorder           외곽 테두리 (9-Slice)
    ├── PanelDecorations      모서리 장식 4개
    ├── TitleArea             TitleBackground + PanelTitle "씨앗 창고"
    ├── CloseButton           닫기 버튼 (Image + 임시 글자 Label)
    ├── ListArea              ListBackground(목록 배경) + SeedGrid(슬롯 12칸) + EmptyInventoryText
    └── PaginationArea        PreviousPageButton / PageIndicator(배경 + PageText "1 / 2") / NextPageButton
```

**슬롯 Hierarchy (SeedWarehouseItem.prefab)** — 1920×1080에서 약 295×211 (가로:세로 1.4, 영역에 맞춰 자동)
```
SeedWarehouseItem
├── SlotBackground            슬롯 배경
├── SlotFrame                 슬롯 테두리
├── EmptySlot                 빈 슬롯 이미지 (페이지의 남는 칸)
└── Content                   씨앗이 있을 때만 보임
    ├── SeedIcon              씨앗 아이콘 (데이터에 아이콘이 없으면 여기 넣은 임시 이미지)
    ├── ElementIcon           속성 아이콘 (+ 임시 글자 ElementLabel)
    ├── CountBackground       보유 수량 배경 + CountText "x8"
    └── SeedName              씨앗 이름
```

**전체 프레임 PNG 적용 방법**
1. `SeedWarehousePanel.prefab`을 열어요.
2. `Window/FullFrameImage`를 켜고 Source Image에 프레임 PNG를 넣어요. 필요하면 Image Type을 Sliced로 바꾸고, Preserve Aspect도 켤 수 있어요.
3. 프레임에 테두리와 장식이 들어 있으면 `PanelBorder`, `PanelDecorations`를 꺼요. 내부 배경까지 들어 있으면 `PanelBackground`, `ListBackground`, `TitleBackground`도 꺼요.
4. 프레임 그림에 맞춰 `TitleArea`, `CloseButton`, `ListArea`, `PaginationArea`의 RectTransform(위치·크기·Anchor)을 옮겨요.
   - 슬롯 크기는 `SeedGrid` 크기에 맞춰 자동으로 계산돼요. 비율은 FitGridCells의 `Cell Aspect`로 정해요.
5. 프레임 PNG에는 씨앗 이름, 수량처럼 바뀌는 글자를 넣지 마세요. 글자는 TextMeshPro로 위에 올라가요.

**이미지 설정**
- 교체는 Image의 **Source Image**만 바꾸면 돼요. 투명 PNG를 쓸 수 있어요.
- Preserve Aspect, Image Type(Simple/Sliced), 색·투명도, Anchor·Pivot은 자유롭게 바꿔도 돼요. 스크립트는 슬롯의 데이터(씨앗 아이콘·이름·속성·수량)와 켜기/끄기만 바꾸고, 위치·크기·색·Image 설정은 덮어쓰지 않아요.
- 9-Slice 이미지는 Sprite Editor에서 Border를 지정하고 Image Type을 Sliced로 바꿔요.
- 장식 이미지는 Raycast Target이 꺼져 있어요. 클릭을 받는 것은 Dim, PanelBackground, 버튼들, SeedGrid(스와이프용 투명 Image)뿐이에요.
- 속성 아이콘은 `Data/ElementIconSet.asset`에서 속성별로 교체해요 (모든 카드에 적용). 실제 아이콘을 넣으면 `Tint`를 흰색으로 두고, 슬롯 프리팹의 `ElementLabel`은 꺼도 돼요.
- 슬롯 디자인을 바꾸려면 `SeedWarehouseItem.prefab`만 수정하면 돼요. 팝업 안의 슬롯 12개는 이 프리팹의 인스턴스예요.

### 4-5. 데이터 연동 (개발)

- 상점 구매(`SaveService.Purchase`)와 씨앗 창고(`SeedInventory.Collect`)는 같은 `SaveData.inventory.items`를 써요. 따로 된 창고 데이터가 없어요.
- 씬을 옮겨도 `GameSession`이 같은 SaveService를 써서 수량이 유지돼요. PlayerPrefs에도 저장돼요.
- 씨앗 이름, 아이콘, 속성은 `SeedDatabase`(Master 데이터)에서 가져오고, 수량만 Save 데이터에서 가져와요. 씨앗 목록이나 수량을 코드에 적어 두지 않았어요.
- 창고가 열린 채로 데이터가 바뀌면 `DataChanged` 이벤트로 바로 갱신돼요. 종류가 줄어 현재 페이지가 없어지면 남은 마지막 페이지로 옮겨요.
- 테스트용 씨앗을 기본으로 주지 않아요. 새 게임은 빈 창고로 시작해요.

### 4-6. 아직 없는 것 (다음 단계)

펫 배치·해제와 관리 UI, 펫 획득, 펫 이동·작업 AI, 씨앗 심기, 작물 선택, 자동 농사, 성장, 물주기, 자동 수확, 수확물 창고, 농사 기술도, 속성 궁합, 시너지, 농사 효율, 오프라인 농사, 레스토랑 재료 연동은 아직 없어요.
- 화롱(불), 포포(바람)는 레스토랑 튜토리얼 펫이라 농장에 두지 않았어요.
- 펫은 최대 3마리 배치 예정이에요. 지금은 `Pets` 아래에 모찌만 있어요.

---

## 5. 복수 구매 팝업 · 획득 팝업

### 5-1. 복수 구매 팝업 (Prefabs/SeedShop/MultiPurchasePanel)

```
MultiPurchasePanel              Anchor·Pivot 오른쪽 아래, 너비 640 고정, 높이 자동
│                               (VerticalLayoutGroup + ContentSizeFitter: Vertical Fit = Preferred Size)
├── PanelBackground             팝업 배경 (Ignore Layout, 팝업 전체로 늘어남 · 9-Slice · Raycast 켬)
├── FrameImage                  전체 프레임 PNG 자리 (Ignore Layout, 기본 꺼짐)
├── PanelBorder                 테두리 (Ignore Layout, 9-Slice)
├── Header                      높이 60 (LayoutElement)
│   ├── SelectedSeedCount       "선택한 씨앗 N종"
│   └── ClearButton             X: 선택 모두 해제
├── SelectedSeedList            ScrollRect + LayoutElement (높이는 스크립트가 정함)
│   ├── ListBackground          목록 안쪽 배경 (9-Slice)
│   ├── Viewport/Content        SelectedSeedPurchaseItem (VerticalLayoutGroup + ContentSizeFitter)
│   └── Scrollbar               넘칠 때만 보임
└── Footer                      높이 146 (LayoutElement) — 항상 맨 아래, 스크롤되지 않음
    ├── TotalRow/TotalPrice     전체 구매 가격
    ├── TotalRow/GoldShortNotice   "○ G 부족" (같은 줄 오른쪽 → 떠도 높이 그대로)
    └── PurchaseButton          일괄 구매
```

```
SelectedSeedPurchaseItem        목록 한 줄 (높이 124, LayoutElement)
├── SlotBackground / SlotFrame  한 줄 배경·테두리
├── IconBackground/SeedIcon     씨앗 아이콘 (데이터 Icon, 없으면 임시 이미지)
├── SeedName / UnitPrice / LineTotal   이름 · 개당 가격 · 이 줄 합계 (글자)
├── RemoveButton                선택 해제
└── QuantitySelector            MIN · − · 수량 · + · MAX (QuantitySelector 프리팹 재사용)
```

**높이 자동 조절**
- 팝업 높이 = 여백 + Header + **목록** + Footer. 목록 높이만 스크립트가 `SelectedSeedList`의 LayoutElement에 넣고, 나머지는 Layout 컴포넌트가 계산합니다.
- 목록 높이 = min(목록 내용 Preferred Height, `Max Visible Rows` 줄 높이, `Max Panel Height` − 나머지). 최대에 닿으면 목록만 스크롤됩니다.
- Pivot이 오른쪽 아래라 **위쪽으로** 늘고 줄어듭니다. 오른쪽·아래 위치와 너비는 바뀌지 않습니다.
- 높이는 **목록 줄 수가 바뀔 때만** 다시 계산합니다 (매 프레임 X). 수량만 바꾸거나 골드 부족 안내가 떠도 크기는 그대로입니다.
- 순환 계산 방지: 목록 내용(Content)은 ScrollRect의 Viewport 안에 있어 팝업 루트의 Layout과 연결되지 않습니다. 팝업 루트 ContentSizeFitter는 자식 LayoutElement 값만 읽습니다.
- `Max Panel Height`(기본 700), `Max Visible Rows`(기본 3)는 MultiPurchasePanel Inspector에서 바꿉니다. 한 줄 높이를 바꾸려면 SelectedSeedPurchaseItem의 LayoutElement(Preferred/Min Height)를 바꿉니다.
- Header·Footer 높이를 바꾸면 각 LayoutElement의 Preferred/Min Height를 같이 바꾸세요.

**프레임 이미지**
- 높이가 바뀌므로 배경·테두리·프레임 PNG는 **9-Slice**로 넣습니다: Sprite Editor에서 Border를 모서리 크기만큼 지정 → Image Type `Sliced`. 그러면 모서리는 그대로, 가운데만 늘어납니다.
- 전체 프레임 PNG를 쓰면 `FrameImage`에 넣고 켠 뒤 `PanelBackground`/`PanelBorder`를 끕니다. 최소 높이(약 390)보다 위아래 Border 합이 작아야 찌그러지지 않습니다.
- 문구(“선택한 씨앗 {0}종”, “총 가격 {0} G”, “{0} G 부족” 등)는 MultiPurchasePanel / SelectedSeedPurchaseItem Inspector에서 바꿉니다.
- 선택한 씨앗이 없으면 팝업을 숨깁니다. 위치는 SeedShopPanel 안 `SafeArea/MultiPurchasePanel`의 Anchored Position(기본 −32, 32)으로 옮깁니다.

### 5-2. 획득 팝업 (Prefabs/Common/AcquisitionPopup)

```
AcquisitionPopup                화면 전체 (CanvasGroup: 전체 Fade)
├── DimBackground               어두운 반투명 오버레이 (Raycast 켬: 뒤쪽 클릭 차단 + 아무 곳 눌러 닫기)
├── OptionalBlur                블러 이미지/머티리얼 자리 (기본 꺼짐, 없어도 정상 동작)
├── GlowEffect                  중앙 빛 (천천히 회전)
├── TitleGroup                  CanvasGroup (제목 Fade In)
│   ├── DecorationImages        제목 양옆 장식
│   ├── TitleImage              제목 배경 이미지
│   └── TitleText               "획득"
├── SparkleEffects              반짝임 장식 (깜빡임)
├── AcquiredItemContainer       ScrollRect: Viewport/Content (CenteredFlowLayout)
└── CloseGuideText              "아무 곳이나 눌러 닫기"
```

```
AcquisitionItemCard             200×240 (카드 크기는 Content의 CenteredFlowLayout `Cell Size`)
└── Visual                      등장 연출(Scale In) 대상
    ├── CardFrame               카드 전체 프레임
    ├── InnerBackground         카드 안쪽 배경
    ├── ItemIcon                아이콘 (Preserve Aspect)
    ├── CardBorder              테두리
    ├── CountBackground/CountText   이번에 받은 수량 "x5"
    └── ItemName                이름 (기본 꺼짐, 켜면 카드 아래에 표시)
```

- **카드 배치:** 가로로 나란히 → 한 줄을 넘으면 다음 줄 → 더 넘치면 스크롤. 줄마다(마지막 줄 포함) 가운데 정렬됩니다.
  간격·한 줄 최대 개수는 `Content`의 CenteredFlowLayout(`Spacing`, `Max Per Row`)에서 바꿉니다.
- **수량:** 카드에는 **이번 구매로 받은 수량**만 표시합니다. 누적 보유 수량은 씨앗 창고에서 봅니다. 같은 씨앗은 카드 1장으로 합칩니다.
- **닫기:** 열린 뒤 `Close Input Delay`(기본 0.3초)가 지난 다음, **새로 누른** 클릭·터치만 받습니다. 구매 버튼을 누른 입력으로는 닫히지 않습니다.
  닫아도 씨앗을 다시 주지 않습니다. 열려 있는 동안 상점 닫기(X)도 막힙니다.
- **연출 (AcquisitionPopup Inspector):** `Use Animation`, Fade In/Out 시간, 제목 지연·Fade 시간, 카드 Scale 시간·간격·시작 크기, 빛 회전 속도, 반짝임 속도.
  `Use Animation`을 끄면 바로 표시됩니다. 효과음은 `Acquire Sound`에 AudioClip을 넣으면 재생됩니다 (비우면 무음).
- 모바일 WebGL을 고려해 블러·후처리는 쓰지 않습니다. 반투명 오버레이만으로 동작합니다.

### 5-3. 이미지 교체 (구매·획득)

| 이미지 | 프리팹 | Hierarchy 위치 | 크기 (1920×1080) | 투명 | 9-Slice |
|---|---|---|---|---|---|
| 선택 강조 / 체크 | SeedItemCard | `SelectedBorder` / `CheckIcon`, `CheckIcon/CheckMark` | 카드+10 / 52×52 | O | O / X |
| 복수 구매 팝업 프레임 | MultiPurchasePanel | `FrameImage` (전체 PNG) 또는 `PanelBackground`+`PanelBorder` (개별) | 640×(390~654) | O | **O (높이 가변)** |
| 목록 안쪽 배경 | MultiPurchasePanel | `SelectedSeedList/ListBackground` | 608×가변 | 선택 | **O** |
| 구매 목록 슬롯 | SelectedSeedPurchaseItem | `SlotBackground`, `SlotFrame`, `IconBackground` | 약 578×124 | 선택 | O |
| 수량 버튼 | QuantitySelector | `MinButton`, `MinusButton`, `PlusButton`, `MaxButton`, `QuantityBox` | 줄 높이 52 | 선택 | O |
| 일괄 구매 버튼 | MultiPurchasePanel | `Footer/PurchaseButton` | 608×84 | 선택 | O |
| 전체 화면 오버레이 | AcquisitionPopup | `DimBackground` (색·투명도도 여기서) | 화면 전체 | O | X |
| 중앙 빛 | AcquisitionPopup | `GlowEffect` | 980×980 | O | X |
| 획득 제목 / 장식 | AcquisitionPopup | `TitleGroup/TitleImage`, `TitleGroup/DecorationImages/*` | 400×112 / 장식별 | O | 선택 |
| 반짝임 | AcquisitionPopup | `SparkleEffects/Sparkle_1~7` | 22~46 | O | X |
| 획득 카드 프레임 / 안쪽 배경 | AcquisitionItemCard | `Visual/CardFrame`, `Visual/InnerBackground`, `Visual/CardBorder` | 200×240 | O | O |
| 획득 수량 배경 | AcquisitionItemCard | `Visual/CountBackground` | 150×46 | O | O |

- **전체 프레임 PNG로 바꾸기:** `FrameImage`(또는 카드의 `CardFrame`)에 PNG를 넣고 켠 뒤, 겹치는 개별 배경·테두리 Image를 끄거나 Source Image를 비웁니다. 글자·버튼·아이콘은 그 위에 그대로 남습니다.
- 장식·빛·반짝임·글자는 **Raycast Target이 꺼져 있습니다.** 켜지 마세요. (켜 둔 것: 버튼, 팝업 배경, 목록 배경, `DimBackground`, 스크롤 `Viewport`)
- 스크립트는 Source Image·색·위치·크기를 덮어쓰지 않습니다. 단, 씨앗 아이콘 칸(`SeedIcon`, `ItemIcon`)은 데이터의 Icon으로 바뀌고, 데이터에 Icon이 없을 때만 프리팹에 넣어 둔 이미지를 씁니다.

### 5-4. 다른 화면에서 획득 팝업 쓰기 (개발)

```csharp
var entries = new List<AcquisitionPopup.Entry>
{
    new AcquisitionPopup.Entry("ing_corn", "옥수수", cornSprite, 3),
};
acquisitionPopup.Show(entries);   // 지급은 호출하는 쪽에서 먼저 끝내고, 팝업은 보여 주기만 합니다
acquisitionPopup.Closed += OnClosed;
```

- 획득 팝업은 구매 로직을 모릅니다. 아이콘·이름·수량만 받으므로 수확, 보상 등 다른 획득 화면에 그대로 쓸 수 있습니다.
- 프리팹을 화면 Canvas의 **맨 마지막 자식**으로 넣으면 됩니다.
