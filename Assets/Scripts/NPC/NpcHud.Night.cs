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

        // 게임 화면의 야간 시야는 UGUI로 깐다. IMGUI로 그리면 박수 점수판 Canvas(정렬 10)까지 덮으므로
        // 바로 아래 정렬(9)에 두고, 구출 미니게임·HUD(IMGUI)는 그 위에 그려진다.
        const int ShadeOrder = 9;
        UnityEngine.UI.RawImage screenShade;

        void LateUpdate()
        {
            var cam = Camera.main;
            bool active = Playing && Night && cam;
            if (!active)
            {
                if (screenShade && screenShade.enabled) screenShade.enabled = false;
                return;
            }
            if (!screenShade)
            {
                var layer = new GameObject("Night Shade", typeof(Canvas), typeof(UnityEngine.UI.RawImage));
                var canvas = layer.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = ShadeOrder;
                screenShade = layer.GetComponent<UnityEngine.UI.RawImage>();
                screenShade.raycastTarget = false;
            }
            screenShade.uvRect = NightUV(new Rect(0, 0, Width, Height),
                ScreenPoint(cam, player.transform.position), SightSize(cam));
            screenShade.texture = nightMask;
            screenShade.enabled = true;
        }

        static Vector2 SightSize(Camera cam) =>
            new Vector2(Width / cam.aspect, Height) * (SightRadius / (2 * cam.orthographicSize));
    }
}
