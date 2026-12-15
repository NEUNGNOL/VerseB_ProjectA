# 손님 노트

레스토랑 주문 화면에서 응대 중인 손님의 종족·금기·선호 재료를, 지식 팩토리에서 해금한 만큼 보여 준다.

## 어디를 고치면 되나

| 바꾸고 싶은 것 | 위치 |
| --- | --- |
| 종족 이름·아이콘, 선호/비선호 재료 목록 | `KnowledgeFactory/Data/Races/race_*.asset` |
| 몇 단계에서 어떤 정보가 열리는지 | `KnowledgeFactory/Data/Stages/know_*_*.asset`의 `Feature Unlocks` (지금은 1=종족 정보, 2=선호, 3=비선호) |
| 안내 문구, 미해금 문구, 재료 없음 문구 | `Data/CustomerNoteSettings.asset` |
| 레스토랑 손님과 종족의 연결 | `Data/CustomerNoteSettings.asset`의 `Species Links`, `Customer Links` |
| 재료 이름·아이콘 | `MasterDatabase`에 등록한 `IngredientData`. 없으면 같은 `Crop Id`의 씨앗 데이터를 쓴다 |
| 패널 이미지·크기·폰트·색 | `Prefabs/CustomerNotePanel.prefab` |
| 재료 한 칸의 이미지·크기 | `Prefabs/IngredientInfoSlot.prefab` |

고친 뒤에는 메뉴 **ProjectA > Customer Note > 데이터 검사**로 빠진 값을 확인한다.

## 이미지 교체

`CustomerNotePanel.prefab`을 열고 해당 오브젝트의 `Image > Source Image`만 바꾼다. 지금은 모두 `Art/Placeholder/cn_*.png` 임시 이미지다.

| 요소 | 오브젝트 |
| --- | --- |
| 패널 배경 (9-Slice) | `Content/BackgroundFrame` |
| 제목 아이콘 | `Header/TitleIcon` |
| 종족 아이콘 기본 이미지 / 잠김 | `Header/RaceIcon`, `Header/RaceLockIcon` |
| 구분선 | `Divider` |
| 자물쇠 | `DislikedSection`, `PreferredSection` 아래 `LockIcon` |
| 비선호·선호 표시 | `DislikedSection`, `PreferredSection`의 `Ingredient Section View > Mark Sprite` |
| 재료 칸 배경 (9-Slice) | `IngredientInfoSlot` 프리팹의 `SlotBackground` |
| 버튼 배경 (9-Slice) / 아이콘 | `ButtonRow/KnowledgeFactoryButton`, 그 아래 `ButtonIcon` |

패널은 재료 수만큼 위로 늘어나고, `InfoScroll`의 `Max Height`를 넘으면 스크롤된다.
위치는 씬에 놓인 `CustomerNotePanel`의 RectTransform(오른쪽 아래 기준)에서 바꾼다.

## 동작

- `RestaurantScreenRouter.CurrentGuest`와 `CurrentGuestChanged`로 손님을 받는다. 매 프레임 조회하지 않는다.
- 해금 여부는 공통 저장의 지식 기록(`FeatureUnlockService`)만 본다. 손님 노트가 따로 저장하는 값은 없다.
- 지식 팩토리 버튼은 `KnowledgeFactoryOverlay.Open(종족 ID)`로 씬을 레스토랑 위에 띄운다(Additive). 닫으면 그 씬만 내려간다.
- 레스토랑 씬을 **Tools > Farm > 레스토랑 메인 씬 만들기**로 다시 만들면 손님 노트가 사라진다. 씬을 연 채로 **ProjectA > Customer Note > 열린 레스토랑 씬에 손님 노트 넣기**를 누르고 저장한다.
