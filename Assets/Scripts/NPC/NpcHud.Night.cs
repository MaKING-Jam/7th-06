using UnityEngine;

namespace MakingJam.NPC
{
    public sealed partial class NpcTeamBridge
    {
        const float SightRadius = 3.7f;
        bool Night => game.CurrentRound == MakingJam.Core.Round.Night;
        Texture2D nightMask;

        bool VisibleAtNight(Vector2 point) => !Night ||
            (point - (Vector2)player.transform.position).sqrMagnitude < SightRadius * SightRadius;

        // 같은 월드 반경을 게임 화면과 미니맵에 투영한다. 밖은 윤곽만 남긴다.
        UnityEngine.UI.RawImage rescueShade;

        Rect NightUV(Rect area, Vector2 center, Vector2 radius)
        {
            if (!nightMask)
            {
                const int n = 256;
                nightMask = new Texture2D(n, n, TextureFormat.RGBA32, false)
                    { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var pixels = new Color32[n * n];
                for (int i = 0; i < pixels.Length; i++)
                {
                    var p = new Vector2(i % n + .5f, i / n + .5f) * (2f / n) - Vector2.one;
                    float t = Mathf.InverseLerp(.42f, .99f, p.magnitude);
                    pixels[i] = new Color(0.008f, .012f, .035f, Mathf.SmoothStep(0, .984f, t));
                }
                nightMask.SetPixels32(pixels);
                nightMask.Apply(false, true);
            }
            return new Rect(.5f + (area.xMin - center.x) / (2 * radius.x),
                .5f + (center.y - area.yMax) / (2 * radius.y),
                area.width / (2 * radius.x), area.height / (2 * radius.y));
        }

        void Shade(Rect area, Vector2 center, Vector2 radius)
        {
            if (!Night || Event.current.type != EventType.Repaint) return;
            var uv = NightUV(area, center, radius);
            GUI.DrawTextureWithTexCoords(area, nightMask, uv);
        }

        static Vector2 SightSize(Camera cam) =>
            new Vector2(Width / cam.aspect, Height) * (SightRadius / (2 * cam.orthographicSize));

        // IMGUI는 캔버스 위에 그려지므로 구출 중에는 패널 뒤에서 같은 야간 마스크를 사용한다.
        void LateUpdate()
        {
            bool active = Playing && Night && solving.HasValue && solving != NpcQuest.Banana;
            if (!active)
            {
                if (rescueShade && rescueShade.enabled) rescueShade.enabled = false;
                return;
            }
            var cam = Camera.main;
            if (!cam) return;
            if (!rescueShade)
            {
                var canvas = GameObject.Find("MiniGameCanvas");
                if (!canvas) return;
                var layer = new GameObject("Night Background", typeof(RectTransform), typeof(UnityEngine.UI.RawImage));
                rescueShade = layer.GetComponent<UnityEngine.UI.RawImage>();
                rescueShade.raycastTarget = false;
                var rect = rescueShade.rectTransform;
                rect.SetParent(canvas.transform, false);
                rect.SetAsFirstSibling();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            rescueShade.uvRect = NightUV(new Rect(0, 0, Width, Height),
                ScreenPoint(cam, player.transform.position), SightSize(cam));
            rescueShade.texture = nightMask;
            rescueShade.enabled = true;
        }

        void OnDisable()
        {
            if (rescueShade) rescueShade.enabled = false;
        }
    }
}
