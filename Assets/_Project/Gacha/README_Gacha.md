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

개발 메뉴 (`Tools > Gacha > 개발: …`): 티켓 +10, 보유 펫 모두 비우기, 시작 펫 넣기(예전 세이브용), 확률 시뮬레이션 1만 회,
오늘 광고 횟수 초기화, 에디터 가짜 광고 결과(끝까지 봄 · 건너뜀 · 광고 없음 · 오류).

## 규칙

| 항목 | 값 |
| --- | --- |
| 비용 | 1회 = 티켓 1장, 10회 = 티켓 10장 |
| 확률 | 등급 먼저: 노멀 80% · 희귀 17% · 신화 3% → 그 등급 안에서 균등하게 1마리 |
| 확인 순서 | 티켓 부족 → 펫 관리 빈 칸 부족 (10회는 빈 칸 10칸 필요) |
| 천장 | 없음 (기획 미정) |
| 광고 보상 | 끝까지 보면 티켓 1장, 하루 10번 (값은 `GachaDatabase`). 기기 현지 날짜 자정에 초기화. 아래 '광고 보고 티켓 받기' |
| 상세보기 · 내 펫 | 펫 관리 씬으로 이동 (`PetManage/README_PetManage.md`) |
| 시작 펫 | 새 게임 때 화롱 · 포포 · 모찌 (팀 `SaveData.CreateNew`) |
| 펫 관리 칸 | 처음 9칸 (`PlayerSlots.DefaultPetSlots`). 8칸이던 예전 세이브도 불러올 때 9칸 |
| 숲으로 돌려보내기 | 펫 관리 화면에서. 칸 부족 팝업의 '펫 관리로' 버튼으로도 감 |

확률은 `GachaDatabase` 에셋에서 만분율(합 10000)로 고칩니다. 합이 10000이 아니거나, 확률이 있는 등급에 펫이 없으면 뽑기를 막고 경고합니다.

## 저장 위치 (팀 세이브, 새 필드 없음)

| 무엇 | 위치 |
| --- | --- |
| 가챠 티켓 | `SaveData.inventory.items`, itemId `ticket_gacha` |
| 보유 펫 | `SaveData.pets` (`PetState`: instanceId, petId, level 1) |
| 펫 관리 칸 수 | `SaveData.player.slots.petSlots` |
| 돌려보내기 | `SaveData.pets`에서 그 `PetState` 1개를 뺌 (`IPetRoster.TryRemovePet`) |
| 광고 하루 횟수 | `SaveData.adRewards` (`placementId` `gacha_ticket`, `dayKey` yyyyMMdd, `count`) |

레스토랑 주방이 펫을 읽을 때: `SaveData.pets`의 petId로 `GachaDatabase.Get(petId)`를 찾으면 이름·속성·잘하는 일이 나오고,
`GachaDatabase.RestaurantAccuracyOf(grade)`가 기본 정확도(60 / 70 / 85%)입니다. `PetElement` 번호는 레스토랑 `Element`와 같습니다.

## 구조

```
Gacha/
├── Scripts/Core/      Project.Gacha.Core (팀 코드 참조 없음)
│   PetTypes · GachaPetData · GachaDatabase · IGachaStore · IRandomSource · GachaDrawer · GachaService
│   PetRelease (숲으로 돌려보내기) · PetGrowth (레벨 · 경험치 · 칸 해금, 펫 관리 화면이 씀)
├── Scripts/Runtime/   Project.Gacha
│   Integration/SaveServiceGachaStore.cs  ← 팀 세이브 타입을 쓰는 유일한 런타임 파일
│   Integration/PetScreenRoute.cs  ← 펫 관리 씬으로 가고 돌아오기
│   UI/  GachaScreen · GachaResultPopup · GachaNoticePopup · PetCardView · GachaUi
├── Editor/            씬 빌더 · 데이터 생성 · 로비 버튼 설치 · 개발 메뉴 · 그림 임포트 설정
├── Art/Pets/          펫 그림 (노멀 10 · 희귀 10, 신화 5종은 아직 없음 → 등급 색 + 첫 글자)
├── Data/              GachaDatabase.asset, Pets/pet_*.asset (메뉴로 생성)
└── Tests/EditMode/    확률 · 진행 · 세이브 연동 테스트
```

손댄 팀 파일: `Intro/Scripts/UI/LobbyScreen.cs` (가챠 · 펫 관리 씬 이동), `Intro/Scripts/Data/Save/SaveData.cs` (시작 펫, 펫 칸 9칸).
로비 프리팹과 Build Settings는 위 메뉴를 실행할 때 바뀝니다.

## 광고 보고 티켓 받기

흐름: 광고 버튼 → `AdRewardService.Check()` (세이브 · 하루 횟수) → `RewardedAds.Show()` → **끝까지 봤을 때만** `Claim()`
→ 티켓 +1 · 오늘 횟수 +1을 한 번의 `Save()`로 저장 (실패하면 둘 다 되돌리고 한 번 더 시도).

| 파일 | 하는 일 |
| --- | --- |
| `Scripts/Core/AdReward.cs` | 하루 횟수 규칙 · `AdRewardService` (팀 코드 참조 없음, 테스트 있음) |
| `Scripts/Runtime/Ads/RewardedAds.cs` | 광고 띄우기. 에디터는 가짜 광고, WebGL은 jslib, 그 밖은 '광고 없음' |
| `Plugins/WebGL/RewardedAds.jslib` | 웹 페이지의 `window.ProjectARewardedAd.show(placementId)`를 부른다 |
| `WebBridge/RewardedAdBridge.js` | 페이지 쪽 광고 자리. 지금은 '광고 연동 대기 중' → Verse8에서 광고를 붙인다 (`WebBridge/README.md`) |

안정성:
- 광고 1개씩만. 요청 번호가 다른 결과 · 두 번째 결과는 버린다 → 보상이 두 번 나가지 않는다.
- 90초 동안 결과가 없으면 실패로 끝내고 버튼을 다시 연다. 보는 동안 소리를 끈다.
- 보는 동안 뽑기 · 뒤로 가기 · 내 펫 · 광고 버튼이 막힌다.
- 기기 시계를 되돌려도 횟수가 다시 차지 않는다 (더 늦은 날짜를 남김). 세이브가 기기에 있어서 서버 검증은 없다.
- 페이지에 광고 함수가 없거나 '광고 없음'이면 티켓을 주지 않고 "지금 볼 수 있는 광고가 없어요".

씬의 광고 버튼이 그림 버튼(글자 꺼짐)이면 남은 횟수는 받은 뒤 토스트로 나온다. 버튼에 보이려면 AdButton 아래 `Text`를 켠다.

## 나중에 붙일 곳

- 다른 광고 자리 (부활 · 무료 아이템 등): `RewardedAds.Show("자리이름", …)` + `AdRewardService`(placementId를 다르게) — 하루 횟수가 자리별로 따로 저장된다.
- 주민 호감도 · 지식 팩토리 보상: `IGachaStore.TryAddTickets`.
- 천장: `GachaService.Draw` 안에서 뽑기 결과를 고칩니다.
