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

## 확인
- 브라우저 콘솔에 `[FarmSaveBridge] 저장 위치: local` (또는 verse8)
- 유니티 로그에 `[Save] 불러옴 …` / `[Save] 저장 완료 …`
