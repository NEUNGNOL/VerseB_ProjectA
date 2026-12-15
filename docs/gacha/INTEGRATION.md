# 가챠 · 펫 관리 연결 안내 (M5)

`Assets/_Project/Gacha`, `Assets/_Project/PetManage` 는 인트로(M1)의 세이브 · 로비 코드에 기대고 있어요.
그래서 M1이 develop에 들어온 뒤, 아래 팀 파일 변경을 함께 넣어야 컴파일돼요.

## 1. 인트로 파일에 추가할 것 (`intro-hooks.patch`)

`git apply --3way docs/gacha/intro-hooks.patch` 로 적용해요. 줄 위치가 달라 실패하면 아래 내용을 손으로 넣어요.

**`Intro/Scripts/Data/Save/SaveData.cs`**
- `SaveData.StarterPetIds` = `pet_hwarong`, `pet_popo`, `pet_mochi` (노션 시작 펫 3마리) 와 `SaveData.AddStarterPets(data)`
- `CreateNew()` 에서 `AddStarterPets(data)` 호출
- `PlayerSlots.DefaultPetSlots = 9`, `petSlots` 기본값 9, `EnsureDefaults` 에서 8칸 이하 예전 세이브를 9칸으로 맞춤

**`Intro/Scripts/UI/LobbyScreen.cs`** (필드 2개, 함수 2개)
```csharp
[SerializeField] private string gachaSceneName = "Gacha";
[SerializeField] private string petManageSceneName = "PetManage";
public void OnClickGacha() => SceneManager.LoadScene(gachaSceneName);
public void OnClickPetManage() => SceneManager.LoadScene(petManageSceneName);
```

## 2. Unity 메뉴로 만들 것

1. `Tools > Gacha > 가챠 씬 만들기 (데이터 포함)` → `Scenes/Gacha.unity` + Build Settings 등록
2. `Tools > Pet Manage > 펫 관리 씬 만들기` → `Scenes/PetManage.unity` + Build Settings 등록
3. `Tools > Gacha > 로비에 가챠 버튼 넣기`, `Tools > Pet Manage > 로비 '펫 관리' 버튼 연결` → `LobbyScreen.prefab`
4. `Window > General > Test Runner > EditMode > Run All`

## 3. 레스토랑 연결 (M2가 들어온 뒤 따로)

레스토랑 영업 준비 화면에 가챠 펫 배치, 주방 배치 저장(`assignment = "kitchen"`), 일한 경험치(조리 · 재료 채우기 1회당 5),
일시정지 메뉴는 레스토랑 코드 위에서 동작해서 M2가 develop에 들어온 뒤 별도 PR로 올려요.
가챠 쪽 규칙은 이미 이 PR에 있어요: `Gacha/Scripts/Core/PetWork.cs` (`PetWorkService`, `PetWorkExp`, `PetPlaces`).
