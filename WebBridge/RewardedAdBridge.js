// RewardedAdBridge.js — Vite로 유니티 WebGL 빌드를 감쌀 때 index.html에서 유니티 로더보다 "먼저" 불러올 것.
//
// 유니티(RewardedAds.jslib)는 window.ProjectARewardedAd.show(placementId) 하나만 부른다.
// show는 Promise를 돌려주고, 아래 중 하나로 끝나야 한다:
//   "completed"   광고를 끝까지 봄 → 게임이 보상을 준다 (이때만)
//   "skipped"     중간에 닫음
//   "unavailable" 지금 볼 광고가 없음 / 아직 연동 전
//   "failed"      오류
// 보상 지급 · 하루 횟수 · 저장은 유니티가 한다. 여기서는 광고만 보여 주고 결과만 돌려준다.
//
// placementId: "gacha_ticket" = 가챠 화면 '광고 보고 티켓 받기' (티켓 3장, 하루 10번)
//
// ── 지금은 "광고 연동 대기 중(Ad Placeholder)" 상태 ──
// Verse8에 올린 뒤 편집창에서 아래 show 안에 Verse8 보상형 광고를 붙인다 (WebBridge/README.md의 지시문).
(function () {
  if (window.ProjectARewardedAd && typeof window.ProjectARewardedAd.show === "function") return; // 이미 붙어 있으면 그대로

  window.ProjectARewardedAd = {
    show: function (placementId) {
      // TODO(Verse8): 여기에 Verse8 보상형 광고(Rewarded Ad)를 붙인다.
      console.info("[RewardedAdBridge] 광고 연동 대기 중 (Ad Placeholder):", placementId);
      return Promise.resolve("unavailable");
    }
  };
})();
