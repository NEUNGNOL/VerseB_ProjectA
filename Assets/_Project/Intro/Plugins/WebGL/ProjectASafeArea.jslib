// CSS env(safe-area-inset-*)를 읽어 "top,right,bottom,left" (뷰포트 대비 비율)로 반환한다.
// index.html의 viewport 메타 태그에 viewport-fit=cover가 있어야 노치 값이 들어온다.
mergeInto(LibraryManager.library, {
  ProjectA_GetSafeAreaInsets: function () {
    var result = "0,0,0,0";
    try {
      var probe = document.getElementById("projecta-safe-probe");
      if (!probe) {
        probe = document.createElement("div");
        probe.id = "projecta-safe-probe";
        probe.style.cssText = "position:fixed;top:0;left:0;width:0;height:0;visibility:hidden;pointer-events:none;" +
          "padding-top:env(safe-area-inset-top);padding-right:env(safe-area-inset-right);" +
          "padding-bottom:env(safe-area-inset-bottom);padding-left:env(safe-area-inset-left);";
        document.body.appendChild(probe);
      }
      var cs = window.getComputedStyle(probe);
      var w = window.innerWidth || 1, h = window.innerHeight || 1;
      result = ((parseFloat(cs.paddingTop) || 0) / h) + "," + ((parseFloat(cs.paddingRight) || 0) / w) + "," +
               ((parseFloat(cs.paddingBottom) || 0) / h) + "," + ((parseFloat(cs.paddingLeft) || 0) / w);
    } catch (e) { }
    var size = lengthBytesUTF8(result) + 1;
    var buffer = _malloc(size);
    stringToUTF8(result, buffer, size);
    return buffer;
  }
});
