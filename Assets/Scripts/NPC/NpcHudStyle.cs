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
        internal static readonly Color BarGold = new Color32(242, 184, 22, 255);
        internal static readonly Color BarMint = new Color32(62, 190, 120, 255);

        // 텍스처 픽셀 = 가상 화면(960×540) 1단위. 테두리 3, 모서리 깎임 5.
        const int PanelSize = 24, PanelCut = 5, PanelLine = 3, PanelBorder = 9;
        const int NoteFontSize = 14, NotePaddingY = 11, NoteGap = 6;
        const int NoteHeight = NoteFontSize + 2 * NotePaddingY;
        static GUIStyle toastStyle, paperStyle, warnStyle, plateStyle, setupStyle, cleanupStyle;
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

        static GUIStyle SliceStyle(Texture2D texture, int border) => new GUIStyle
        {
            normal = { background = texture },
            border = new RectOffset(border, border, border, border)
        };

        void EnsureStyles()
        {
            if (paperStyle == null || !paperStyle.normal.background)
            {
                toastStyle = SliceStyle(ChamferTexture(new Color32(19, 33, 63, 218),
                    new Color32(19, 33, 63, 218)), PanelBorder);
                paperStyle = SliceStyle(ChamferTexture(PaperFill, Outline), PanelBorder);
                warnStyle = SliceStyle(ChamferTexture(WarnFill, Outline), PanelBorder);
                plateStyle = SliceStyle(ChamferTexture(PlateFill, Outline), PanelBorder);
                setupStyle = SliceStyle(ChamferTexture(Color.Lerp(PaperFill, BarGold, .75f), Outline), PanelBorder);
                cleanupStyle = SliceStyle(ChamferTexture(Color.Lerp(PaperFill, BarMint, .55f), Outline), PanelBorder);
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

        const int HintPadding = 7;

        // 미니맵 위의 알림은 내용 너비만큼만 그린다. 위험 상태는 일반 알림과 색으로 구분한다.
        float Toast(float right, float bottom, string text, bool warning, float alpha = 1f)
        {
            EnsureStyles();
            // 실제 표시할 픽셀 크기로 측정해야 한글이 두 번째 줄로 밀리지 않는다.
            float sx = Screen.width / Width, sy = Screen.height / Height;
            panelText.fontSize = Mathf.Max(1, Mathf.RoundToInt(12 * sy));
            panelText.wordWrap = false;
            var content = new GUIContent(text);
            float desired = Mathf.Ceil(panelText.CalcSize(content).x) + 4;
            float pixels = Mathf.Min(232 * sx, desired);
            panelText.wordWrap = desired > pixels;
            float width = pixels / sx;
            float height = Mathf.Max(24, Mathf.Ceil(panelText.CalcHeight(content, pixels)) / sy + 8);
            var area = new Rect(right - width - 27, bottom - height, width + 27, height);
            var previous = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha);
            toastStyle.Draw(area, false, false, false, false);
            var accent = warning ? Coral : Gold;
            accent.a = alpha;
            Fill(new Rect(area.x + 8, area.center.y - 4, 3, 8), accent);
            panelText.normal.textColor = GameFont.ImGuiTextColor(new Color(1, .98f, .92f, alpha));
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            panelText.Draw(new Rect(Mathf.Round((area.x + 17) * sx), Mathf.Round(area.y * sy),
                pixels, Mathf.Ceil(height * sy)), content, false, false, false, false);
            GUI.matrix = matrix;
            GUI.color = previous;
            return area.y - 3;
        }

        // 글자 길이에 맞춘 판. center를 기준으로 가운데 정렬하고 화면 밖으로 나가지 않게 한다.
        Rect Note(float centerX, float y, string text, Tone tone, float maxWidth = 460, int size = NoteFontSize, float progress = 0f, bool compact = false, bool nearTarget = false)
        {
            EnsureStyles();
            panelText.fontSize = size;
            var content = new GUIContent(text);
            float paddingX = compact ? 11 : tone == Tone.Plate ? 24 : 18;
            float naturalWidth = Mathf.Ceil(panelText.CalcSize(content).x);
            float textWidth = Mathf.Min(naturalWidth, maxWidth - 2 * paddingX);
            panelText.wordWrap = textWidth < naturalWidth;
            float width = textWidth + 2 * paddingX;
            float height = (panelText.wordWrap ? panelText.CalcHeight(content, textWidth) : size) + 2 * (compact ? HintPadding : NotePaddingY);
            var area = new Rect(Mathf.Clamp(centerX - width / 2, 4, Width - width - 4), y, width, height);
            if (nearTarget) area = PlaceHint(area, new Vector2(centerX, y));
            Panel(area, tone);
            if (progress > 0 && Event.current.type == EventType.Repaint)
            {
                // Clip the full panel so the corners stay fixed as the fill advances.
                GUI.BeginGroup(new Rect(area.x, area.y, width * Mathf.Clamp01(progress), height));
                var style = tone == Tone.Good ? cleanupStyle : setupStyle;
                style.Draw(new Rect(0, 0, width, height), false, false, false, false);
                GUI.EndGroup();
            }
            panelText.normal.textColor = GameFont.ImGuiTextColor(InkOf(tone));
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

        // 이름표: 흰 테두리를 두른 굵은 글자(프로토타입의 외곽선 글자).
        void Outlined(Rect area, string text, GUIStyle style, Color color, Color edge)
        {
            var previous = style.normal.textColor;
            var content = new GUIContent(text);
            style.normal.textColor = GameFont.ImGuiTextColor(edge);
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0)
                    CrispLabel(new Rect(area.x + dx * 1.2f, area.y + dy * 1.2f, area.width, area.height), content, style);
            style.normal.textColor = GameFont.ImGuiTextColor(color);
            CrispLabel(area, content, style);
            style.normal.textColor = previous;
        }
    }
}
