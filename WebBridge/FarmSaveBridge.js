// FarmSaveBridge.js — Vite로 유니티 WebGL 빌드를 감쌀 때 index.html에서 유니티 로더보다 "먼저" 불러올 것.
//
// 유니티(FarmSave.jslib)는 window.FarmSaveBridge.load() / save(json) 만 부른다.
// 어디에 저장할지는 여기서 고르므로, 로컬 ↔ Verse8 전환에 유니티 재빌드가 필요 없다.
//
// 저장 위치 고르는 순서:
//   1) URL 쿼리 ?save=local | verse8            (테스트용 강제)
//   2) window.FARM_SAVE_TARGET                  (Vite: main.js에서 import.meta.env.VITE_SAVE_TARGET 를 넣어 줌)
//   3) 자동: window.__VERSE8_BRIDGE__ 가 있으면 verse8, 없으면 local
//
// Verse8 쪽 약속 (notes/verse8-save-request.md 와 같음):
//   window.__VERSE8_BRIDGE__ = { server: { remoteFunction(name, args) → Promise }, isGuest?: () → Promise<boolean> }
//   서버 함수 saveGame(data) / loadGame() → data 또는 null
//
// 주의: Verse8은 게임을 iframe 안에서 돌린다. iOS Safari 등에서는 iframe 안 localStorage가
//       막히거나 금방 지워질 수 있다 → 실패하면 메모리에만 두고 경고한다 (새로고침하면 사라짐).
(function () {
  var STORAGE_KEY = "farm_save_v1";
  var memory = null;

  function pickTarget() {
    var q = new URLSearchParams(window.location.search).get("save");
    if (q === "local" || q === "verse8") return q;
    if (window.FARM_SAVE_TARGET === "local" || window.FARM_SAVE_TARGET === "verse8") return window.FARM_SAVE_TARGET;
    return window.__VERSE8_BRIDGE__ ? "verse8" : "local";
  }

  var local = {
    load: function () {
      try {
        return Promise.resolve(window.localStorage.getItem(STORAGE_KEY));
      } catch (e) {
        console.warn("[FarmSaveBridge] localStorage를 쓸 수 없어 메모리 저장을 씁니다.", e);
        return Promise.resolve(memory);
      }
    },
    save: function (json) {
      try {
        window.localStorage.setItem(STORAGE_KEY, json);
        return Promise.resolve(true);
      } catch (e) {
        console.warn("[FarmSaveBridge] localStorage 저장 실패 → 메모리에만 저장(새로고침하면 사라짐).", e);
        memory = json;
        return Promise.resolve(true);
      }
    }
  };

  var verse8 = {
    bridge: function () { return window.__VERSE8_BRIDGE__; },
    isGuest: function () {
      var b = this.bridge();
      return b && typeof b.isGuest === "function" ? Promise.resolve(b.isGuest()) : Promise.resolve(false);
    },
    load: function () {
      var self = this;
      return self.isGuest().then(function (guest) {
        if (guest) {
          console.warn("[FarmSaveBridge] 게스트라 이 기기에만 저장합니다 (로그인하면 계정 저장).");
          return local.load();
        }
        return self.bridge().server.remoteFunction("loadGame", []).then(function (data) {
          return data ? JSON.stringify(data) : null;
        });
      });
    },
    save: function (json) {
      var self = this;
      return self.isGuest().then(function (guest) {
        if (guest) return local.save(json);
        return self.bridge().server.remoteFunction("saveGame", [JSON.parse(json)]).then(function () {
          return true;
        });
      });
    }
  };

  // 저장 위치는 처음 load/save가 불릴 때 고른다.
  // (Vite의 module 스크립트가 FARM_SAVE_TARGET을 나중에 넣어도 반영되도록)
  var impl = null;
  function current() {
    if (impl) return impl;
    var target = pickTarget();
    if (target === "verse8" && !window.__VERSE8_BRIDGE__) {
      console.warn("[FarmSaveBridge] verse8을 골랐지만 __VERSE8_BRIDGE__가 없어 local로 저장합니다.");
    }
    impl = target === "verse8" && window.__VERSE8_BRIDGE__ ? verse8 : local;
    console.log("[FarmSaveBridge] 저장 위치:", impl === verse8 ? "verse8" : "local");
    return impl;
  }

  window.FarmSaveBridge = {
    target: function () { return current() === verse8 ? "verse8" : "local"; },
    load: function () { return current().load(); },
    save: function (json) { return current().save(json); }
  };
})();
