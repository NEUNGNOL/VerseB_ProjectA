// 유니티 WebGL ↔ 브라우저 저장 브리지.
// C#(WebGLSaveService)이 FarmSave_Load / FarmSave_Save를 부르면,
// 페이지에 있는 window.FarmSaveBridge(load/save, Promise 반환)를 호출하고
// 결과를 SendMessage로 SaveSystem 게임오브젝트에 돌려준다.
// 실제 저장 위치(localStorage / Verse8)는 Vite 쪽 FarmSaveBridge.js가 고른다.
// jslib는 빌드와 같은 스코프에서 실행되므로 SendMessage를 바로 쓸 수 있다 (Unity 2022.3 매뉴얼).
mergeInto(LibraryManager.library, {
  FarmSave_Load: function (receiverPtr) {
    var receiver = UTF8ToString(receiverPtr);
    var bridge = window.FarmSaveBridge;
    if (!bridge || typeof bridge.load !== "function") {
      console.warn("[FarmSave] window.FarmSaveBridge가 없어 저장 없이 시작합니다.");
      SendMessage(receiver, "OnLoadResult", "");
      return;
    }
    Promise.resolve()
      .then(function () { return bridge.load(); })
      .then(function (json) { SendMessage(receiver, "OnLoadResult", json || ""); })
      .catch(function (e) {
        console.warn("[FarmSave] 불러오기 실패", e);
        SendMessage(receiver, "OnLoadResult", "");
      });
  },

  FarmSave_Save: function (jsonPtr, receiverPtr) {
    var json = UTF8ToString(jsonPtr);
    var receiver = UTF8ToString(receiverPtr);
    var bridge = window.FarmSaveBridge;
    if (!bridge || typeof bridge.save !== "function") {
      console.warn("[FarmSave] window.FarmSaveBridge가 없어 저장하지 못했습니다.");
      SendMessage(receiver, "OnSaveResult", "0");
      return;
    }
    Promise.resolve()
      .then(function () { return bridge.save(json); })
      .then(function (ok) { SendMessage(receiver, "OnSaveResult", ok === false ? "0" : "1"); })
      .catch(function (e) {
        console.warn("[FarmSave] 저장 실패", e);
        SendMessage(receiver, "OnSaveResult", "0");
      });
  }
});
