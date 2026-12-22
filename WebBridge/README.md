# WebBridge — Vite로 감쌀 때 쓰는 JS

유니티 프로젝트 바깥(Assets 밖)에 두는 참고 파일이에요. 유니티 빌드에는 들어가지 않아요.

## FarmSaveBridge.js
유니티 WebGL 빌드가 저장할 때 부르는 `window.FarmSaveBridge`를 만들어요.

1. Vite 프로젝트의 `public/` 등에 복사하고, `index.html`에서 **유니티 로더 스크립트보다 먼저** 불러와요.
   ```html
   <script src="./FarmSaveBridge.js"></script>
   <script src="./Build/xxx.loader.js"></script>
   ```
2. 저장 위치 고르기
   - 개발: `.env`에 `VITE_SAVE_TARGET=local`, 배포: `VITE_SAVE_TARGET=verse8`
   - `main.js`(또는 index.html의 module 스크립트)에서 브리지보다 먼저: `window.FARM_SAVE_TARGET = import.meta.env.VITE_SAVE_TARGET;`
   - 테스트로 강제하려면 URL에 `?save=local` 또는 `?save=verse8`
   - 아무것도 없으면 `window.__VERSE8_BRIDGE__`가 있을 때 verse8, 없으면 local
3. Verse8 쪽 서버 함수(`saveGame` / `loadGame`)와 `window.__VERSE8_BRIDGE__`는 `notes/verse8-save-request.md` 요청문 그대로예요.

## RewardedAdBridge.js (보상형 광고 자리)
유니티 WebGL 빌드가 광고를 띄울 때 부르는 `window.ProjectARewardedAd.show(placementId)`를 만들어요.
지금은 **광고 연동 대기 중(Ad Placeholder)** 이라 항상 `"unavailable"`을 돌려주고, 게임은 "지금 볼 수 있는 광고가 없어요"만 보여 줘요 (티켓 안 줌).

1. FarmSaveBridge.js와 같이 `public/`에 복사하고, `index.html`에서 **유니티 로더 스크립트보다 먼저** 불러와요.
   ```html
   <script src="./FarmSaveBridge.js"></script>
   <script src="./RewardedAdBridge.js"></script>
   <script src="./Build/xxx.loader.js"></script>
   ```
2. Verse8에 push한 뒤, 편집창에 아래 지시문을 넣어 광고를 붙여요.

   > `RewardedAdBridge.js`의 `window.ProjectARewardedAd.show(placementId)` 안에 Verse8 보상형 광고(Rewarded Ad)를 붙여 줘.
   > show는 Promise를 돌려주고, 광고를 끝까지 보면 `"completed"`, 중간에 닫으면 `"skipped"`, 볼 광고가 없으면 `"unavailable"`, 오류면 `"failed"`로 끝나야 해.
   > 보상 지급 · 하루 횟수 · 저장은 유니티가 하니까 여기서는 결과 글자만 돌려주고, 다른 파일과 유니티 빌드는 바꾸지 마.
   > placementId `"gacha_ticket"`은 가챠 화면의 '광고 보고 티켓 받기'야.

3. 테스트: 배포 링크 → 가챠 → 광고 버튼 → 5초 TEST MODE 광고를 끝까지 봄 → "티켓 3장을 받았어요 · 오늘 남은 광고 9번", 티켓 +3.
   닫으면 "광고를 끝까지 보면 티켓을 받아요"이고 티켓은 그대로여야 해요.

## 확인
- 브라우저 콘솔에 `[FarmSaveBridge] 저장 위치: local` (또는 verse8)
- 유니티 로그에 `[Save] 불러옴 …` / `[Save] 저장 완료 …`
- 광고: 브라우저 콘솔에 `[RewardedAdBridge] …`, 유니티 로그에 `[RewardedAds] 광고 #1 결과: Completed`
