using UnityEngine;

namespace MakingJam.NPC
{
    // 인게임 HUD(크림색 판 + 진한 남색 테두리, 모서리를 깎은 팔각 판, 파란 명판)와 같은 모양으로
    // 알림·장치 말풍선·진행 막대를 그린다. 텍스처는 코드로 만들어 9분할로 늘린다.
    public sealed partial class NpcTeamBridge
    {
        enum Tone { Info, Warn, Good, Plate }

        static readonly Color PaperFill = new Color32(245, 234, 216, 255);
        static readonly Color WarnFill = new Color32(255, 226, 216, 255);
        static readonly Color PlateFill = new Color32(13, 78, 158, 255);
        static readonly Color Outline = new Color32(27, 28, 46, 255);
        static readonly Color NavyText = new Color32(27, 38, 72, 255);
        static readonly Color RedText = new Color32(214, 46, 40, 255);
        static readonly Color GreenText = new Color32(32, 128, 78, 255);
        static readonly Color CreamText = new Color32(255, 246, 228, 255);
        static readonly Color Rivet = new Color32(242, 190, 40, 255);
        static readonly Color BarGold = new Color32(242, 184, 22, 255);
        static readonly Color BarMint = new Color32(62, 190, 120, 255);

        // 텍스처 픽셀 = 가상 화면(960×540) 1단위. 테두리 3, 모서리 깎임 5.
        const int PanelSize = 24, PanelCut = 5, PanelLine = 3, PanelBorder = 9;
        const int NoteFontSize = 14, NotePaddingY = 11, NoteGap = 6;
        const int NoteHeight = NoteFontSize + 2 * NotePaddingY;
        static GUIStyle paperStyle, warnStyle, plateStyle, trackStyle, fillStyle;
        GUIStyle panelText;

        static Texture2D ChamferTexture(Color fill, Color line)
        {
            var texture = new Texture2D(PanelSize, PanelSize, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            float h = PanelSize / 2f - .5f;
            for (int y = 0; y < PanelSize; y++)
            for (int x = 0; x < PanelSize; x++)
            {
                float px = Mathf.Abs(x + .5f - PanelSize / 2f), py = Mathf.Abs(y + .5f - PanelSize / 2f);
                // 팔각형까지의 거리: 안쪽이 음수
                float d = Mathf.Max(px - h, py - h, (px + py - (2 * h - PanelCut)) / 1.41421356f);
                float outside = Mathf.Clamp01(d + .5f);
                float inner = Mathf.Clamp01(d + PanelLine + .5f);
                var c = Color.Lerp(fill, line, inner);
                c.a *= 1 - outside;
                texture.SetPixel(x, y, c);
            }
            texture.Apply(false, true);
            return texture;
        }

        static Texture2D RoundTexture(Color fill, int size, float radius)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            float h = size / 2f - .5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var q = new Vector2(Mathf.Abs(x + .5f - size / 2f), Mathf.Abs(y + .5f - size / 2f)) - Vector2.one * (h - radius);
                float d = Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - radius;
                var c = fill;
                c.a *= 1 - Mathf.Clamp01(d + .5f);
                texture.SetPixel(x, y, c);
            }
            texture.Apply(false, true);
            return texture;
        }

        static GUIStyle SliceStyle(Texture2D texture, int border) => new GUIStyle
        {
            normal = { background = texture },
            border = new RectOffset(border, border, border, border)
        };

        void EnsureStyles()
        {
            if (paperStyle == null || !paperStyle.normal.background)
            {
                paperStyle = SliceStyle(ChamferTexture(PaperFill, Outline), PanelBorder);
                warnStyle = SliceStyle(ChamferTexture(WarnFill, Outline), PanelBorder);
                plateStyle = SliceStyle(ChamferTexture(PlateFill, Outline), PanelBorder);
                trackStyle = SliceStyle(RoundTexture(Outline, 12, 5), 6);
                fillStyle = SliceStyle(RoundTexture(Color.white, 8, 3), 3);
            }
            panelText ??= new GUIStyle(caption) { fontStyle = FontStyle.Bold, padding = new RectOffset() };
        }

        static GUIStyle StyleOf(Tone tone) => tone == Tone.Warn ? warnStyle : tone == Tone.Plate ? plateStyle : paperStyle;

        static Color InkOf(Tone tone) => tone switch
        {
            Tone.Warn => RedText,
            Tone.Good => GreenText,
            Tone.Plate => CreamText,
            _ => NavyText
        };

        void Panel(Rect area, Tone tone)
        {
            if (Event.current.type != EventType.Repaint) return;
            EnsureStyles();
            StyleOf(tone).Draw(area, false, false, false, false);
            if (tone != Tone.Plate || area.width < 40) return;
            // 파란 명판 양 끝의 금색 리벳
            float y = area.center.y - 1.5f;
            Fill(new Rect(area.x + 6, y, 3, 3), Rivet);
            Fill(new Rect(area.xMax - 9, y, 3, 3), Rivet);
        }

        // 글자 길이에 맞춘 판. center를 기준으로 가운데 정렬하고 화면 밖으로 나가지 않게 한다.
        Rect Note(float centerX, float y, string text, Tone tone, float maxWidth = 460, int size = NoteFontSize)
        {
            EnsureStyles();
            panelText.fontSize = size;
            var content = new GUIContent(text);
            float paddingX = tone == Tone.Plate ? 24 : 18;
            float naturalWidth = Mathf.Ceil(panelText.CalcSize(content).x);
            float textWidth = Mathf.Min(naturalWidth, maxWidth - 2 * paddingX);
            panelText.wordWrap = textWidth < naturalWidth;
            float width = textWidth + 2 * paddingX;
            float height = (panelText.wordWrap ? panelText.CalcHeight(content, textWidth) : size) + 2 * NotePaddingY;
            var area = new Rect(Mathf.Clamp(centerX - width / 2, 4, Width - width - 4), y, width, height);
            Panel(area, tone);
            panelText.normal.textColor = InkOf(tone);
            CrispLabel(new Rect(area.x + paddingX, area.y, textWidth, area.height), content, panelText);
            return area;
        }

        // 960×540 가상 화면을 늘리면 글자가 번진다. 같은 자리를 실제 화면 픽셀 크기의 글자로 그린다.
        static void CrispLabel(Rect area, GUIContent content, GUIStyle style)
        {
            var matrix = GUI.matrix;
            Vector2 min = matrix.MultiplyPoint3x4(new Vector3(area.xMin, area.yMin, 0));
            Vector2 max = matrix.MultiplyPoint3x4(new Vector3(area.xMax, area.yMax, 0));
            // 그리기 단계에서만, 마우스 호버 색 없이(normal 색으로) 그린다.
            if (Event.current.type != EventType.Repaint) return;
            int size = style.fontSize;
            var clipping = style.clipping;
            style.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * (max.y - min.y) / Mathf.Max(1, area.height)));
            // 픽셀 글자는 반올림 때문에 1~2px 넓어질 수 있어 잘라 내지 않는다.
            style.clipping = TextClipping.Overflow;
            GUI.matrix = Matrix4x4.identity;
            style.Draw(Rect.MinMaxRect(Mathf.Round(min.x), Mathf.Round(min.y), Mathf.Round(max.x), Mathf.Round(max.y)),
                content, false, false, false, false);
            GUI.matrix = matrix;
            style.fontSize = size;
            style.clipping = clipping;
        }

        // HUD의 박수 게이지처럼 남색 둥근 홈 안에 색 막대를 채운다.
        void Bar(float x, float y, float width, float progress, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            EnsureStyles();
            x = Mathf.Clamp(x, 0, Width - width);
            var track = new Rect(x, y, width, 12);
            trackStyle.Draw(track, false, false, false, false);
            float fill = (width - 6) * Mathf.Clamp01(progress);
            if (fill < 1) return;
            GUI.color = color;
            var bar = new Rect(x + 3, y + 3, fill, 6);
            if (fill >= 6) fillStyle.Draw(bar, false, false, false, false);
            else GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        // 이름표: 흰 테두리를 두른 굵은 글자(프로토타입의 외곽선 글자).
        void Outlined(Rect area, string text, GUIStyle style, Color color, Color edge)
        {
            var previous = style.normal.textColor;
            var content = new GUIContent(text);
            style.normal.textColor = edge;
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0)
                    CrispLabel(new Rect(area.x + dx * 1.2f, area.y + dy * 1.2f, area.width, area.height), content, style);
            style.normal.textColor = color;
            CrispLabel(area, content, style);
            style.normal.textColor = previous;
        }
    }
}
