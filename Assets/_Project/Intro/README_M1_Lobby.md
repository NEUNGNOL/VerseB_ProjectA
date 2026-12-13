# M1 로비 · 캐릭터 변경 가이드

Unity 2022.3.62f2 기준. 코드를 고치지 않고 이미지·배치·데이터를 바꾸는 방법을 정리했다.

## 화면 구조

`Prefabs/UI/Screens/LobbyScreen.prefab` (아래에 있을수록 앞에 그려진다)

```
LobbyScreen
├ BackgroundLayer / Background        전체 배경
├ CharacterLayer
│  └ LobbyCharacterContainer          전신 이미지의 공통 위치·크기
│     └ LobbyCharacterImage           캐릭터별 보정이 적용되는 이미지
├ HUDLayer / SafeArea                 프로필·재화·대사창·가게 소식·메뉴 버튼
│  └ CharacterChangeButton            캐릭터 변경 버튼
├ PopupLayer / CharacterSelectionPopup
└ LobbySystems                        캐릭터 공급자, 로비 이미지 컨트롤러
```

설정·프로필 수정·확인 팝업은 타이틀 화면도 함께 쓰므로 Entry 씬의 `Canvas/Popups`에 그대로 있고, 로비보다 앞에 그려진다.

## 이미지 교체

| 바꿀 것 | 위치 |
|---|---|
| 로비 배경 | LobbyScreen → `Background/Image`의 Source Image |
| 캐릭터 전신 이미지 | `Data/Master/Character/char_*.asset` → Lobby Sprite |
| 카드 일러스트 / 카드 배경 | 같은 에셋 → Card Sprite / Card Background Sprite |
| 변경 버튼 배경 / 아이콘 | LobbyScreen → `CharacterChangeButton` / 그 아래 `Icon` |
| 팝업 전체 틀 | `Prefabs/UI/Popups/CharacterSelectionPopup` → `PopupFrameImage` |
| 닫기·이전·다음 버튼 | 같은 프리팹 → `CloseButton`, `PreviousButton`, `NextButton` |
| 카드 틀 / 강조 테두리 / 현재 표시 | `Prefabs/UI/Lobby/CharacterCard` → `CardFrame` / `SelectionBorder` / `CurrentBadge` |

- 전신 이미지는 **투명 배경 PNG**여야 한다. 흰 배경이 들어 있으면 로비에 흰 사각형이 보인다.
- 이미지는 비율을 유지하고 발밑을 기준으로 화면 맨 아래에 붙는다. 권장 비율은 2:3(예: 1024×1536).
- 팝업 틀을 PNG 한 장으로 통째로 넣을 때는 `PopupFrameImage`의 Image Type을 Simple로 바꾼다.
- 로비 전신 이미지는 이제 선택한 캐릭터를 따른다. `CharacterAppearance.asset`의 Full Body 칸은 로비에서 쓰지 않는다(초상화는 그대로 사용).
- 임시 이미지는 `Art/Placeholder/Lobby/`에 있다.

## 크기·위치 조절

| 바꿀 것 | 위치 |
|---|---|
| 모든 캐릭터의 공통 위치·크기 | `LobbyCharacterContainer`의 RectTransform. 높이는 Anchor Max Y(0.88 = 화면 높이의 88%) |
| 특정 캐릭터만 보정 | `char_*.asset`의 Lobby Scale / Offset X / Offset Y (기본 1 / 0 / 0) |
| 변경 버튼 위치·크기 | `CharacterChangeButton`의 RectTransform |
| 팝업 크기 | `Panel`의 RectTransform |
| 카드 크기 | `CharacterCard`의 RectTransform |
| 카드 간격 | `Content`의 Horizontal Layout Group → Spacing |
| 한 화면에 보이는 카드 수 | `CharacterScrollView`의 너비. 4장 = 카드 300×4 + 간격 28×3 + 여백 24 = 1308 |
| 휠 스크롤 속도 | `CharacterScrollView`의 Scroll Sensitivity |
| 팝업·화살표 애니메이션 시간 | `CharacterSelectionPopup`의 Popup Animation Time / Step Scroll Time |

코드는 컨테이너와 팝업의 RectTransform을 바꾸지 않으므로 Inspector에서 정한 값이 실행 후에도 유지된다.

## 캐릭터 대사 수정

1. Project 창에서 `Data/Master/Character/char_*.asset`을 클릭한다(캐릭터마다 하나).
2. Inspector의 **Lobby Lines**에서 글자를 고친다. `+`/`-`로 추가·삭제하고, 왼쪽 손잡이를 끌어 순서를 바꾼다.
3. Ctrl+S로 저장한다.

- 대사창이나 캐릭터를 누를 때마다 위에서부터 차례로 나오고, 끝나면 처음으로 돌아간다. 캐릭터를 바꾸면 그 캐릭터의 첫 대사부터 나온다.
- 두 줄(약 40자) 이내를 권장한다. 길면 글자가 자동으로 작아진다.
- 대사가 하나도 없는 캐릭터는 기본 대사(`LobbyScreen` 프리팹의 Speech Line)를 보여 준다.
- Play 중에 고쳐도 다음 클릭부터 바로 보인다.

## 캐릭터 추가

1. `Data/Master/Character`에서 Create → ProjectA → Master → Character. ID는 겹치지 않게 정한다.
2. `Data/Master/MasterDatabase.asset`의 Characters에 넣는다.
3. 테스트로 획득한 상태를 만들려면 `Data/Content/MockCharacterCollection.asset`의 Owned Character Ids에 ID를 추가한다.

카드는 획득 목록에 맞춰 자동으로 만들어진다. 목록에 없는 캐릭터는 나오지 않는다.

## 데이터 구조

| 구분 | 내용 |
|---|---|
| Master | `CharacterData`: 이름, 이미지, 보정값 |
| Save | `SaveData.lobbyCharacterId`(로비 캐릭터), `SaveData.ownedCharacterIds`(획득 목록, 지식팩토리 연동용. 지금은 비어 있음) |
| Runtime | `CharacterSelectionPopup`: 열림 여부, 카드 목록, 스크롤 |

저장한 캐릭터가 획득 목록에 없으면 기본 캐릭터를 보여 준다. 저장값은 지우지 않는다.

## 지식팩토리 연동

UI는 `ICharacterCollectionProvider`만 사용하므로 공급자만 바꾸면 된다.

1. `CharacterCollectionProvider`를 상속해 `OwnedCharacterIds`와 `DefaultCharacterId`를 구현한다.
2. 획득 목록이 바뀌면 `RaiseCollectionChanged()`를 호출한다. 로비와 열려 있는 팝업이 바로 갱신된다.
3. `LobbySystems`에서 `MockCharacterProvider`를 새 컴포넌트로 바꾸고, LobbyScreen의 Character Provider 칸에 연결한다.

로비 캐릭터 선택과 저장은 베이스 클래스가 처리한다.

## 타이틀(로그인) 화면

`Prefabs/UI/Screens/TitleScreen.prefab`

```
TitleScreen
├ BackgroundLayer / Background / Image   전체 화면 일러스트 (맨 아래)
└ HUDLayer / SafeArea                    제목, 버튼, 안내 글자
```

- 일러스트는 `Image`의 Source Image에 넣는다. 넣으면 안내 글자는 자동으로 사라진다.
- 16:9(1920×1080 이상)를 권장한다. 화면 비율이 다르면 비율을 유지한 채 화면을 꽉 채우고, 넘치는 가장자리는 잘린다. 중요한 그림은 가운데에 둔다.
- 왼쪽에는 제목과 버튼이 올라오므로 주인공은 가운데~오른쪽에 두는 것이 좋다.

## 테스트

Test Runner → EditMode → `ProjectA.Intro.Tests.EditMode` (8개)
