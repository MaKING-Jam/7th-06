// 챌린지 결과 카드 PNG를 브라우저에서 내려받는다. 외부 서버 없이 Blob URL만 쓴다.
// itch.io iframe처럼 다운로드가 막힌 환경을 위해 같은 그림을 화면 위에 띄워
// 길게 누르거나 마우스 오른쪽 버튼으로 저장(또는 화면 캡처)할 수 있게 한다.
var HeroSelfResultImage = {
  // 라이브러리 객체 안의 함수 묶음은 빌드에서 직렬화되지 않으므로 $함수 두 개로 나눈다.
  $HeroSelfImageBlob: function (pointer, length) {
    var bytes = new Uint8Array(HEAPU8.subarray(pointer, pointer + length));
    return new Blob([bytes], { type: "image/png" });
  },

  $HeroSelfImageOverlay: function (blob, fileName) {
    var old = document.getElementById("hero-self-result-image");
    if (old) old.remove();
    var url = URL.createObjectURL(blob);
    var overlay = document.createElement("div");
    overlay.id = "hero-self-result-image";
    overlay.style.cssText = "position:fixed;inset:0;z-index:2147483647;background:rgba(16,16,24,.92);" +
      "display:flex;flex-direction:column;align-items:center;justify-content:center;gap:12px;" +
      "font-family:sans-serif;color:#fff6e4;text-align:center;padding:16px;box-sizing:border-box;";
    var image = document.createElement("img");
    image.src = url;
    image.alt = fileName;
    image.style.cssText = "max-width:92%;max-height:72%;border:3px solid #1b1c2e;border-radius:8px;";
    var caption = document.createElement("div");
    caption.textContent = "이미지를 길게 누르거나 마우스 오른쪽 버튼으로 저장하세요. 저장이 안 되면 화면을 캡처해 주세요.";
    caption.style.cssText = "font-size:15px;line-height:1.4;max-width:560px;";
    var close = document.createElement("button");
    close.textContent = "닫기";
    close.style.cssText = "font-size:16px;padding:8px 22px;border:3px solid #1b1c2e;border-radius:10px;" +
      "background:#f2b816;color:#1b2648;font-weight:bold;cursor:pointer;";
    close.onclick = function () {
      overlay.remove();
      URL.revokeObjectURL(url);
      var canvas = document.querySelector("canvas");
      if (canvas) canvas.focus();
    };
    overlay.appendChild(image);
    overlay.appendChild(caption);
    overlay.appendChild(close);
    document.body.appendChild(overlay);
  },

  // 반환값: 1 = 다운로드 시작, 2 = 저장용 그림을 화면에 띄움
  HeroSelfSaveImage__deps: ["$HeroSelfImageBlob", "$HeroSelfImageOverlay"],
  HeroSelfSaveImage: function (pointer, length, fileNamePointer) {
    var fileName = UTF8ToString(fileNamePointer);
    var blob = HeroSelfImageBlob(pointer, length);
    // iOS 브라우저는 Blob 다운로드를 무시하거나 새 탭으로 여는 경우가 많아 바로 그림을 띄운다.
    var ios = /iPad|iPhone|iPod/.test(navigator.userAgent) ||
      (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);
    if (ios) {
      HeroSelfImageOverlay(blob, fileName);
      return 2;
    }
    try {
      var url = URL.createObjectURL(blob);
      var link = document.createElement("a");
      link.href = url;
      link.download = fileName;
      link.style.display = "none";
      document.body.appendChild(link);
      link.click();
      document.body.removeChild(link);
      setTimeout(function () { URL.revokeObjectURL(url); }, 10000);
      return 1;
    } catch (error) {
      console.warn("Result image download failed", error);
      HeroSelfImageOverlay(blob, fileName);
      return 2;
    }
  },

  // 다운로드가 보이지 않을 때 플레이어가 직접 여는 그림 보기
  HeroSelfShowImage__deps: ["$HeroSelfImageBlob", "$HeroSelfImageOverlay"],
  HeroSelfShowImage: function (pointer, length, fileNamePointer) {
    HeroSelfImageOverlay(HeroSelfImageBlob(pointer, length), UTF8ToString(fileNamePointer));
  }
};

mergeInto(LibraryManager.library, HeroSelfResultImage);
