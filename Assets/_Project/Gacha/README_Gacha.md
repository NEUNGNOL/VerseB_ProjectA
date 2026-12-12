# 가챠 (펫 뽑기)

로비 → 가챠 씬에서 티켓으로 펫을 1회 / 10회 뽑고, 뽑은 펫을 게임 세이브의 펫 목록에 저장합니다.
기준 문서: 노션 '시스템 디자인 - 가챠', '컨텐츠 리스트 - 펫', '시스템 디자인 - 펫 관리'.

## 처음 한 번 할 일 (Unity 메뉴)

0. 펫 그림 20장(`pet_*.png`)을 `Assets/_Project/Gacha/Art/Pets/`에 넣습니다. (저장소가 PNG를 Git LFS로 관리해서 PR에는 그림을 넣지 못했습니다. 프로젝트 파일 `art/pets/cropped/`에 있습니다.) 그림이 없어도 동작하고, 카드에 등급 색 + 첫 글자가 나옵니다.
1. **Tools > Gacha > 가챠 씬 만들기 (데이터 포함)**
   펫 25종 데이터(`Data/Pets`)와 `Data/GachaDatabase.asset`을 만들고, `Scenes/Gacha.unity`를 만들어 Build Settings에 추가합니다.
2. **Tools > Gacha > 로비에 가챠 버튼 넣기**
   로비 프리팹의 '펫 관리' 버튼을 복제해 '가챠' 버튼을 만듭니다. 위치·아이콘은 프리팹에서 다듬어 주세요.
3. Entry 씬에서 Play → 캐릭터 생성 → 로비 → 가챠.

개발 메뉴 (`Tools > Gacha > 개발: …`): 티켓 +10, 보유 펫 모두 비우기, 시작 펫 넣기(예전 세이브용), 확률 시뮬레이션 1만 회.

## 규칙

| 항목 | 값 |
| --- | --- |
| 비용 | 1회 = 티켓 1장, 10회 = 티켓 10장 |
| 확률 | 등급 먼저: 노멀 80% · 희귀 17% · 신화 3% → 그 등급 안에서 균등하게 1마리 |
| 확인 순서 | 티켓 부족 → 펫 관리 빈 칸 부족 (10회는 빈 칸 10칸 필요) |
| 천장 | 없음 (기획 미정) |
| 광고 보상 | 1회 3장, 하루 10번 (값만 `GachaDatabase`에 있음, 버튼은 '준비 중') |
| 상세보기 | 펫 관리 화면이 없어서 '준비 중' |
| 시작 펫 | 새 게임 때 화롱 · 포포 · 모찌 (팀 `SaveData.CreateNew`) |
| 펫 관리 칸 | 처음 9칸 (`PlayerSlots.DefaultPetSlots`). 8칸이던 예전 세이브도 불러올 때 9칸 |
| 숲으로 돌려보내기 | 가챠 화면 '내 펫' 또는 칸 부족 팝업의 '펫 돌려보내기'. 9칸씩 한 페이지, 확인 창 후 1마리 제거. 농장·주방에서 일하는 펫(`assignment`가 있는 펫)은 막음. 되돌릴 수 없음 |

확률은 `GachaDatabase` 에셋에서 만분율(합 10000)로 고칩니다. 합이 10000이 아니거나, 확률이 있는 등급에 펫이 없으면 뽑기를 막고 경고합니다.

## 저장 위치 (팀 세이브, 새 필드 없음)

| 무엇 | 위치 |
| --- | --- |
| 가챠 티켓 | `SaveData.inventory.items`, itemId `ticket_gacha` |
| 보유 펫 | `SaveData.pets` (`PetState`: instanceId, petId, level 1) |
| 펫 관리 칸 수 | `SaveData.player.slots.petSlots` |
| 돌려보내기 | `SaveData.pets`에서 그 `PetState` 1개를 뺌 (`IPetRoster.TryRemovePet`) |

레스토랑 주방이 펫을 읽을 때: `SaveData.pets`의 petId로 `GachaDatabase.Get(petId)`를 찾으면 이름·속성·잘하는 일이 나오고,
`GachaDatabase.RestaurantAccuracyOf(grade)`가 기본 정확도(60 / 70 / 85%)입니다. `PetElement` 번호는 레스토랑 `Element`와 같습니다.

## 구조

```
Gacha/
├── Scripts/Core/      Project.Gacha.Core (팀 코드 참조 없음)
│   PetTypes · GachaPetData · GachaDatabase · IGachaStore · IRandomSource · GachaDrawer · GachaService
│   PetRelease (IPetRoster · PetReleaseService: 숲으로 돌려보내기)
├── Scripts/Runtime/   Project.Gacha
│   Integration/SaveServiceGachaStore.cs  ← 팀 세이브 타입을 쓰는 유일한 런타임 파일
│   UI/  GachaScreen · GachaResultPopup · GachaNoticePopup · PetCardView · PetReleasePopup · PetSlotView · GachaUi
├── Editor/            씬 빌더 · 데이터 생성 · 로비 버튼 설치 · 개발 메뉴 · 그림 임포트 설정
├── Art/Pets/          펫 그림 (노멀 10 · 희귀 10, 신화 5종은 아직 없음 → 등급 색 + 첫 글자)
├── Data/              GachaDatabase.asset, Pets/pet_*.asset (메뉴로 생성)
└── Tests/EditMode/    확률 · 진행 · 세이브 연동 테스트
```

손댄 팀 파일: `Intro/Scripts/UI/LobbyScreen.cs` (가챠 씬 이동 한 줄), `Intro/Scripts/Data/Save/SaveData.cs` (시작 펫, 펫 칸 9칸).
로비 프리팹과 Build Settings는 위 메뉴를 실행할 때 바뀝니다.

## 나중에 붙일 곳

- 광고: `GachaScreen.OnClickAd` 에서 시청 완료 시 `store.TryAddTickets(database.AdTicketReward)` (하루 `AdDailyLimit`번).
- 주민 호감도 · 지식 팩토리 보상: `IGachaStore.TryAddTickets`.
- 펫 관리 화면: `GachaScreen.OnClickDetail`.
- 천장: `GachaService.Draw` 안에서 뽑기 결과를 고칩니다.
