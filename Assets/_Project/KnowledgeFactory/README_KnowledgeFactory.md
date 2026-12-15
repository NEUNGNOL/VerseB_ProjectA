# 지식 팩토리

로비 오른쪽 위 **지식 팩토리** 버튼 → `Scenes/KnowledgeFactoryScene`. 종족 5개 × 지식 5단계를 코인으로 해금하고 보상을 받는다.

## 어디를 고치면 되나

| 바꾸고 싶은 것 | 위치 |
| --- | --- |
| 종족 이름·아이콘·탭 이미지·선호/비선호 재료·로비 캐릭터 | `Data/Races/race_*.asset` |
| 지식 제목·설명·본문·비용·보상·일러스트·슬롯 배경 | `Data/Stages/know_<종족>_<단계>.asset` |
| 종족 순서, 보상 종류별 기본 아이콘·이름 | `Data/KnowledgeFactoryDatabase.asset` |
| 5단계 보상 캐릭터의 카드/로비 이미지·대사 | `Data/Characters/char_kf_*.asset` |
| 탭·단계 줄·보상 칸·팝업의 모양과 크기 | `Prefabs/*.prefab` |
| 수첩·배경·제목·코인·닫기 버튼의 이미지와 위치 | `KnowledgeFactoryScene` |

배치는 모두 씬과 프리팹에서 정한다. 코드는 실행 중에 위치·크기를 바꾸지 않는다 (화면이 좁으면 `Notebook` 전체를 같은 비율로 줄이기만 한다).

## 이미지 교체

이미지마다 따로 된 `Image`라서 `Source Image`만 바꾸면 된다. 지금은 모두 `Art/Placeholder/kf_*.png` 임시 이미지다.

| 화면 | 오브젝트 |
| --- | --- |
| 배경 | `BackgroundLayer/BackgroundImage` |
| 수첩 프레임 | `NotebookLayer/NotebookFrameImage` |
| 왼쪽·오른쪽 종이 | `LeftPageBackground`, `RightPageBackground` (한 장짜리 수첩 이미지를 쓰면 두 Image를 끈다) |
| 일러스트 틀 | `RightPage/IllustrationDetailLayout/IllustrationFrame` |

- 테두리가 있는 판 이미지는 `Image Type`이 Sliced다. 테두리를 나누지 않은 그림을 넣을 때는 Simple로 바꾼다.
- 일러스트는 비율을 유지한 채 틀 안에 들어간다. 클릭하면 같은 이미지가 크게 열린다.

## 데이터 규칙

- 단계 상태: 잠김 → 해금 가능 → 보상 수령 가능 → 완료. 보상이 없는 단계는 해금하면 바로 완료다.
- 보상에 `Illustration`이 있으면 오른쪽 페이지가 **일러스트 포함형**, 없으면 **미포함형**이 된다.
- 보상 칸은 `Rewards` 개수만큼 생긴다. `Reward Id`는 씨앗이면 `SeedData`의 ID, 티켓이면 `ticket_gacha`.
- `Feature Unlocks`: 종족 정보 공개 / 선호 재료 안내 / 비선호 재료 안내 / 로비 캐릭터 배치.
- 고친 뒤에는 메뉴 **ProjectA > Knowledge > 데이터 검사**로 빠진 값을 확인한다.
- 테스트용 메뉴: `개발: 코인 +20,000`, `개발: 지식 진행도 초기화`.

## 개발자 모드 (임시)

지식 팩토리 화면 왼쪽 아래의 버튼으로 코인 지급, 무료 해금, 해금 초기화를 할 수 있다. 에디터와 Development Build에서만 나온다.
필요 없어지면 `Scripts/DevMode` 폴더와 `DevMode.meta`, 이 문단만 지우면 된다. 다른 곳에서 참조하지 않는다.

## 저장

- 진행도는 `SaveData.knowledge` (`unlocked`, `rewardClaimed`), 보상은 `SaveData.inventory.items`, 캐릭터는 `SaveData.ownedCharacterIds`.
- 코인 차감과 해금, 보상 지급과 수령 표시는 각각 한 번에 저장한다. 저장에 실패하면 둘 다 되돌린다 (`KnowledgeSaveAdapter`).

## 다른 시스템과 연결

**씨앗 창고**: 씨앗 상점과 같은 인벤토리에 씨앗 ID로 들어가므로 따로 연결할 것이 없다.

**레스토랑**: `IRaceKnowledgeQuery`로 묻는다. 레스토랑 주문 화면의 손님 노트가 이 정보를 쓴다 (`CustomerNote/README_CustomerNote.md`).

다른 씬을 그대로 둔 채 띄우려면 `KnowledgeFactoryOverlay.Open("race_elf")`를 쓴다. 그 종족 탭이 열리고, 닫으면 원래 화면으로 돌아간다.

```csharp
IRaceKnowledgeQuery knowledge = new FeatureUnlockService(database, GameSession.GetOrCreateSave());
if (knowledge.CanShowRaceInfo("race_elf")) { /* 종족 정보 */ }
var disliked = knowledge.GetDislikedIngredientIds("race_elf"); // 3단계 전이면 빈 목록
```

진행도 없이 화면만 만들 때는 같은 인터페이스인 `Data/Mock/MockRaceKnowledge.asset`을 쓴다. `KnowledgeChanged`는 같은 인스턴스에서 해금할 때만 온다. 씬이 나뉘어 있으면 씬에 들어올 때 다시 물으면 된다.

**로비 캐릭터**: 5단계를 해금하면 `RaceMaster`의 `Lobby Character Ids`가 획득 캐릭터에 추가된다. 실제 캐릭터를 쓰려면 `CharacterData`를 만들어 `MasterDatabase`에 넣고 그 ID로 바꾼다. 로비의 `KnowledgeCharacterProvider`가 기존 캐릭터 목록 뒤에 이어서 보여 준다.

## 아직 임시인 것

지식 본문, 종족별 선호·비선호 재료, 모든 이미지, 보상 캐릭터 5명(`char_kf_01`~`05`).
