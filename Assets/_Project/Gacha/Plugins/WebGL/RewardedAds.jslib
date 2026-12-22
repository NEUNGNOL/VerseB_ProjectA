// 유니티 WebGL ↔ 웹 페이지 보상형 광고 브리지.
// C#(Gacha.Ads.RewardedAds)이 ProjectARewardedAd_Show를 부르면,
// 페이지에 있는 window.ProjectARewardedAd.show(placementId)(Promise 반환)를 호출하고
// 결과를 SendMessage로 돌려준다: "요청번호|completed|skipped|notready|failed".
//
// 실제 광고(Verse8 보상형 광고)는 페이지 쪽 WebBridge/RewardedAdBridge.js 안에서 붙인다.
// 그 함수가 없으면 "notready" → 게임은 "준비 중"을 보여 주고 보상은 주지 않는다.
// 결과는 한 번만 보낸다 (Promise와 예외가 둘 다 와도 첫 번째만).
mergeInto(LibraryManager.library, {
  ProjectARewardedAd_Show: function (placementPtr, receiverPtr, requestId) {
    var placement = UTF8ToString(placementPtr);
    var receiver = UTF8ToString(receiverPtr);
    var sent = false;

    function reply(result) {
      if (sent) return;
      sent = true;
      SendMessage(receiver, "OnAdResult", requestId + "|" + result);
    }

    function normalize(r) {
      if (r === true) return "completed";
      if (r === false) return "skipped";
      if (r && typeof r === "object") r = r.result || r.status;
      r = String(r || "").toLowerCase();
      if (r === "completed" || r === "skipped" || r === "notready" || r === "failed") return r;
      if (r === "unavailable") return "notready";
      return "failed";
    }

    var bridge = window.ProjectARewardedAd;
    if (!bridge || typeof bridge.show !== "function") {
      console.warn("[RewardedAds] window.ProjectARewardedAd가 없어 광고를 띄우지 않습니다.");
      reply("notready");
      return;
    }

    try {
      Promise.resolve(bridge.show(placement)).then(
        function (r) { reply(normalize(r)); },
        function (e) { console.warn("[RewardedAds] 광고 오류", e); reply("failed"); }
      );
    } catch (e) {
      console.warn("[RewardedAds] 광고 오류", e);
      reply("failed");
    }
  }
});
