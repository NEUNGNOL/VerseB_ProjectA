# 펫 관리

보유한 펫을 보고 키우는 화면입니다. 기준 문서: 노션 '시스템 디자인 - 펫 관리', '시스템 디자인 - 메인 시스템' 3-4 · 3-5.

## 처음 한 번 할 일 (Unity 메뉴)

1. **Tools > Pet Manage > 펫 관리 씬 만들기**: `Scenes/PetManage.unity`를 만들고 Build Settings에 추가합니다.
2. **Tools > Pet Manage > 로비 '펫 관리' 버튼 연결**: 로비의 '준비 중' 펫 관리 버튼을 이 화면에 연결합니다. (가챠 버튼은 이 버튼을 복제해 만들어서, 가챠 버튼을 먼저 넣어 두세요.)
3. **Tools > Gacha > 가챠 씬 만들기 (데이터 포함)** 도 다시 실행합니다. 가챠의 '내 펫'과 '상세보기'가 이 화면으로 옵니다.

개발 메뉴: `Tools > Pet Manage > 개발: 모든 펫 경험치 +100`, `개발: 코인 +1000`.

## 화면

| 위치 | 내용 |
| --- | --- |
| 좌측 상단 | 뒤로 가기. 들어온 곳(로비 또는 가챠)으로 돌아감 |
| 우측 상단 | 코인(세이브의 골드) |
| 왼쪽 | 칸 목록 9칸 한 페이지, 아래 좌우 화살표. 칸마다 그림 · 이름 · 레벨 · 속성 점, 레벨업 가능하면 UP, 배치된 펫은 '일하는 중' |
| 왼쪽 잠긴 칸 | 다음 1칸은 '1000코인으로 열기', 그 뒤는 '잠긴 칸' |
| 오른쪽 | 그림 · 등급 · 이름 · 속성, 잘하는 · 좋아하는 · 싫어하는 일, 레벨 · 경험치 막대, 레벨업, 맨 아래 숲으로 돌려보내기 |

가챠 상세보기로 들어오면 그 종류 중 가장 최근에 얻은 펫이 골라져 있습니다.

## 규칙

| 항목 | 값 |
| --- | --- |
| 레벨 | 1 ~ 30. 다음 레벨까지 100 × 1.1^(레벨 − 1)을 10 단위로 반올림 (30레벨까지 총 14,860) |
| 레벨업 | 경험치가 다 찼을 때 버튼으로 1레벨. 넘친 경험치는 이어짐. 30레벨이면 경험치를 더 쌓지 않음 |
| 경험치 얻기 | 농장 수확 1개당 10, 레스토랑 일 1회당 5 (좋아하는 일 +20%, 싫어하는 일 −20%). 레스토랑은 연결됨 (`Gacha/Scripts/Core/PetWork.cs`, `Restaurant/Scripts/Integration/GamePetRoster.cs`). 농장은 `PetWorkService.AddExp`로 넣으면 됨 |
| 칸 | 처음 9칸. 1000코인으로 1칸씩 해금, 최대 27칸 (최대값은 문서에 없어 임시) |
| 숲으로 돌려보내기 | 확인 창 후 1마리 제거, 되돌릴 수 없음. 농장 · 주방에서 일하는 펫은 막음 |

## 구조

- 규칙(코어): `Gacha/Scripts/Core/PetGrowth.cs` (`PetLevelTable`, `PetSlotRules`, `IPetManageStore`, `PetGrowthService`), `PetRelease.cs`
- 세이브: `Gacha/Scripts/Runtime/Integration/SaveServiceGachaStore.cs` (`PetState.level` · `exp`, `player.gold`, `slots.petSlots`). 새 세이브 필드 없음
- 이동: `Gacha/Scripts/Runtime/Integration/PetScreenRoute.cs`
- 화면: `PetManage/Scripts/` `PetManageScreen` · `PetListCell` · `PetDetailPanel`
- 테스트: `Gacha/Tests/EditMode/PetGrowthTests.cs`, `SaveServiceGachaStoreTests.cs`

## 아직 없는 것

- 농장 배치 · 수확 경험치 연결 (주방은 레스토랑 영업 준비 화면에서 배치 → assignment "kitchen")
- 펫 관리 화면의 '배치 버튼' (노션 메인 시스템 5-4)
- 10 · 20 · 30레벨 잘하는 일 속도 보너스(+n%, 수치 미정)
- 자물쇠 아이콘 그림 (지금은 글자)
