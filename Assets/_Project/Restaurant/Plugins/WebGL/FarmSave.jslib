// 유니티 WebGL ↔ 브라우저 저장 브리지.
// C#(WebGLSaveService)이 FarmSave_Load / FarmSave_Save를 부르면,
// 페이지에 있는 window.FarmSaveBridge(load/save, Promise 반환)를 호출하고
// 결과를 SendMessage로 SaveSystem 게임오브젝트에 돌려준다.
// 실제 저장 위치(localStorage / Verse8)는 Vite 쪽 FarmSaveBridge.js가 고른다.
// 페이지에 FarmSaveBridge가 없으면(기본 WebGL 템플릿 빌드) 브라우저 localStorage에 직접 저장한다.
// jslib는 빌드와 같은 스코프에서 실행되므로 SendMessage를 바로 쓸 수 있다 (Unity 2022.3 매뉴얼).
mergeInto(LibraryManager.library, {
  FarmSave_Load: function (receiverPtr) {
    var receiver = UTF8ToString(receiverPtr);
    var bridge = window.FarmSaveBridge;
    if (!bridge || typeof bridge.load !== "function") {
      var stored = "";
      try { stored = window.localStorage.getItem("ProjectA.RestaurantSave") || ""; }
      catch (e) { console.warn("[FarmSave] localStorage를 읽지 못했습니다.", e); }
      SendMessage(receiver, "OnLoadResult", stored);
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
      var ok = "1";
      try { window.localStorage.setItem("ProjectA.RestaurantSave", json); }
      catch (e) { console.warn("[FarmSave] localStorage에 저장하지 못했습니다.", e); ok = "0"; }
      SendMessage(receiver, "OnSaveResult", ok);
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
