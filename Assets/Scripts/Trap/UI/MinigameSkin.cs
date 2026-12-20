using MakingJam.NPC;
using UnityEngine;
using C = MinigameColors;
using T = MinigameTextures;

// 미니게임·박수 유도·컷인 화면의 그리기 도구. 좌표는 모두 960×540 가상 화면 기준.
// 사용법: Begin() → Board()/Key()/Bar()/Label()... → End()
public static class MinigameSkin
{
    public const float Width = 960, Height = 540;

    // 미니게임 판은 늘 같은 자리, 같은 크기로 뜬다.
    public static readonly Rect Card = new Rect(Width / 2 - 290, Height / 2 - 140, 580, 300);

    static Matrix4x4 savedMatrix;
    static Color savedColor;
    static GUIStyle text, titleText;

    public static bool Repaint => Event.current != null && Event.current.type == EventType.Repaint;

    public static void Begin()
    {
        savedMatrix = GUI.matrix;
        savedColor = GUI.color;
        GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / Width, Screen.height / Height, 1));
    }

    public static void End()
    {
        GUI.matrix = savedMatrix;
        GUI.color = savedColor;
    }

    // ── 판 ────────────────────────────────────────────────────

    // 화면을 어둡게 깔고 카드 + 명판 제목 + 설명 한 줄을 그린다.
    // pop: 열리는 연출(0→1), flash: 실패 시 붉게 번쩍이는 세기(0→1)
    public static Rect Board(string title, string subtitle, float pop = 1f, float flash = 0f)
    {
        if (!Repaint) return Card;
        Fill(new Rect(0, 0, Width, Height), C.Shade.WithAlpha(C.Shade.a * Mathf.Clamp01(pop * 1.5f)));
        var card = Scaled(Card, Mathf.Lerp(.86f, 1f, EaseOutBack(Mathf.Clamp01(pop))));
        Tint(T.RoundFill, new Rect(card.x + 6, card.y + 8, card.width, card.height), new Color(0, 0, 0, .22f));
        T.Panel.Draw(card, false, false, false, false);
        if (flash > 0) Tint(T.RoundFill, Inset(card, 6), C.Coral.WithAlpha(Mathf.Clamp01(flash) * .35f));
        TitlePlate(card, title);
        if (!string.IsNullOrEmpty(subtitle))
            Label(new Rect(card.x, card.y + 30, card.width, 24), subtitle, 15, C.Muted);
        return card;
    }

    static void TitlePlate(Rect card, string title)
    {
        const int size = 22;
        float width = Mathf.Max(220, Measure(title, size, true) + 70);
        var head = new Rect(card.center.x - width / 2, card.y - 22, width, 46);
        T.Plate.Draw(head, false, false, false, false);
        Fill(new Rect(head.x + 9, head.center.y - 2, 4, 4), C.Gold);
        Fill(new Rect(head.xMax - 13, head.center.y - 2, 4, 4), C.Gold);
        Label(head, title, size, C.Cream, TextAnchor.MiddleCenter, true, true);
    }

    // ── 부품 ──────────────────────────────────────────────────

    // 아래쪽 두께가 있는 키캡. pressed면 눌려 내려가고, glow면 금색으로 숨 쉬듯 빛난다.
    public static void Key(Rect r, string label, Color face, bool pressed = false, int size = 30, Color? ink = null, bool glow = false)
    {
        if (!Repaint) return;
        Label(KeyCap(r, face, pressed, glow), label, size, ink ?? C.Ink, TextAnchor.MiddleCenter, true);
    }

    // 방향 키캡: 글자 아래에 작은 방향 화살표 (게임 방법 화면의 WASD 키캡과 같은 모양)
    public static void DirectionKey(Rect r, string label, float degrees, Color face, bool pressed = false,
        int size = 30, Color? ink = null, bool glow = false)
    {
        if (!Repaint) return;
        var top = KeyCap(r, face, pressed, glow);
        var color = ink ?? C.Ink;
        Label(new Rect(top.x, top.y, top.width, top.height * .68f), label, size, color, TextAnchor.MiddleCenter, true);
        Arrow(new Vector2(top.center.x, top.y + top.height * .76f), top.height * .22f, degrees, color);
    }

    // 키캡 몸통을 그리고, 글자를 올릴 윗면 영역을 돌려준다.
    static Rect KeyCap(Rect r, Color face, bool pressed, bool glow)
    {
        const float lip = 6;
        float drop = pressed ? lip - 2 : 0;
        if (glow)
        {
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 9f);
            Tint(T.RoundFill, Inset(r, -7), C.Gold.WithAlpha(.35f + .35f * pulse));
        }
        Tint(T.RoundFill, new Rect(r.x, r.y + lip, r.width, r.height - lip), C.Navy);
        var top = new Rect(r.x, r.y + drop, r.width, r.height - lip);
        Tint(T.RoundFill, top, face);
        Tint(T.RoundFill, new Rect(top.x + 5, top.y + 4, top.width - 10, top.height * .35f), Color.white.WithAlpha(.35f));
        Tint(T.RoundLine, new Rect(r.x, r.y + drop, r.width, r.height - drop), C.Navy);
        return top;
    }

    // 방향 화살표. degrees: 0 = 위, 90 = 오른쪽, 180 = 아래, 270 = 왼쪽
    public static void Arrow(Vector2 center, float size, float degrees, Color color)
    {
        if (!Repaint) return;
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(new Rect(center.x - size / 2, center.y - size / 2, size, size), T.ArrowTo(degrees));
        GUI.color = previous;
    }

    // 둥근 막대 게이지
    public static void Bar(Rect r, float value, Color fill)
    {
        if (!Repaint) return;
        Tint(T.RoundFill, r, C.Navy);
        var inner = Inset(r, 3);
        Tint(T.RoundFill, inner, C.Track);
        value = Mathf.Clamp01(value);
        if (value <= 0) return;
        GUI.BeginGroup(new Rect(inner.x, inner.y, inner.width * value, inner.height));
        Tint(T.RoundFill, new Rect(0, 0, inner.width, inner.height), fill);
        Tint(T.RoundFill, new Rect(4, 2, inner.width - 8, inner.height * .35f), Color.white.WithAlpha(.3f));
        GUI.EndGroup();
    }

    // 남은 시간 막대: 30% 아래로 내려가면 붉게 깜빡인다.
    public static void TimeBar(Rect r, float value)
    {
        value = Mathf.Clamp01(value);
        var color = value > .3f ? C.Gold : Color.Lerp(C.Coral, C.Gold, .5f + .5f * Mathf.Sin(Time.unscaledTime * 18f));
        Bar(r, value, color);
    }

    public static void Round(Rect r, Color color, bool outline = false)
    {
        if (!Repaint) return;
        Tint(T.RoundFill, r, color);
        if (outline) Tint(T.RoundLine, r, C.Navy);
    }

    public static void Fill(Rect r, Color color)
    {
        if (!Repaint) return;
        var previous = GUI.color;
        GUI.color = color * new Color(1, 1, 1, previous.a);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    // 판정 도장 (PERFECT! / GOOD! / MISS!). age: 찍힌 뒤 지난 초
    public static void Stamp(Vector2 center, string result, float age)
    {
        if (string.IsNullOrEmpty(result)) return;
        float scale = Mathf.Lerp(1.8f, 1f, EaseOutBack(Mathf.Clamp01(age * 4f)));
        var matrix = GUI.matrix;
        GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), center);
        Label(new Rect(center.x - 150, center.y - 30, 300, 60), result.ToUpperInvariant() + "!", 40, C.Of(result),
            TextAnchor.MiddleCenter, true, true);
        GUI.matrix = matrix;
    }

    // ── 그림 ──────────────────────────────────────────────────

    // 가운데 기준으로 그림을 그린다. flip: 좌우 반전, angle: 도 단위 회전
    public static void Picture(Texture texture, Vector2 center, float height, float alpha = 1f, bool flip = false, float angle = 0f)
    {
        if (!texture) return;
        float width = height * texture.width / texture.height;
        Draw(texture, new Rect(center.x - width / 2, center.y - height / 2, width, height),
            flip ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1), center, alpha, angle);
    }

    // 가로로 여러 칸이 붙은 그림에서 한 칸만 그린다.
    public static void Cell(Texture texture, int columns, int column, Vector2 center, float height, float alpha = 1f, float angle = 0f)
    {
        if (!texture) return;
        float width = height * texture.width / columns / texture.height;
        Draw(texture, new Rect(center.x - width / 2, center.y - height / 2, width, height),
            new Rect((float)column / columns, 0, 1f / columns, 1), center, alpha, angle);
    }

    // 비율을 유지한 채 영역을 꽉 채우도록 잘라서 그린다.
    public static void Cover(Texture texture, Rect area)
    {
        if (!texture || !Repaint) return;
        float target = area.width / area.height, source = (float)texture.width / texture.height;
        var uv = target > source
            ? new Rect(0, (1 - source / target) * .5f, 1, source / target)
            : new Rect((1 - target / source) * .5f, 0, target / source, 1);
        GUI.DrawTextureWithTexCoords(area, texture, uv);
    }

    static void Draw(Texture texture, Rect area, Rect uv, Vector2 pivot, float alpha, float angle)
    {
        if (!Repaint) return;
        var matrix = GUI.matrix;
        var previous = GUI.color;
        if (angle != 0) GUIUtility.RotateAroundPivot(angle, pivot);
        GUI.color = previous * new Color(1, 1, 1, alpha);
        GUI.DrawTextureWithTexCoords(area, texture, uv);
        GUI.color = previous;
        GUI.matrix = matrix;
    }

    // ── 글자 ──────────────────────────────────────────────────

    // 960×540을 늘리면 글자가 번지므로 실제 화면 픽셀 크기로 다시 그린다. outline이면 외곽선을 두른다.
    // title: 큰 제목 글꼴(KBO 다이아고딕)로 그린다.
    public static void Label(Rect area, string value, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter,
        bool outline = false, bool title = false)
    {
        if (!Repaint || string.IsNullOrEmpty(value)) return;
        var style = TextStyle(title);
        style.alignment = anchor;
        var content = new GUIContent(value);
        if (outline)
        {
            var edge = (color.grayscale > .5f ? C.Navy : C.Cream).WithAlpha(color.a);
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0)
                    Crisp(style, new Rect(area.x + dx * 1.4f, area.y + dy * 1.4f, area.width, area.height), content, size, edge);
        }
        Crisp(style, area, content, size, color);
    }

    static void Crisp(GUIStyle style, Rect area, GUIContent content, int size, Color color)
    {
        var matrix = GUI.matrix;
        Vector2 min = matrix.MultiplyPoint3x4(new Vector3(area.xMin, area.yMin, 0));
        Vector2 max = matrix.MultiplyPoint3x4(new Vector3(area.xMax, area.yMax, 0));
        style.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * (max.y - min.y) / Mathf.Max(1, area.height)));
        style.normal.textColor = GameFont.ImGuiTextColor(color);
        GUI.matrix = Matrix4x4.identity;
        style.Draw(Rect.MinMaxRect(Mathf.Round(min.x), Mathf.Round(min.y), Mathf.Round(max.x), Mathf.Round(max.y)),
            content, false, false, false, false);
        GUI.matrix = matrix;
    }

    static float Measure(string value, int size, bool title = false)
    {
        var style = TextStyle(title);
        float scale = Screen.height / Height;
        style.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * scale));
        return style.CalcSize(new GUIContent(value)).x / Mathf.Max(.01f, scale);
    }

    static GUIStyle TextStyle(bool title = false) =>
        title ? titleText ??= NewTextStyle(GameFont.Title(), FontStyle.Normal) : text ??= NewTextStyle(GameFont.Get(), FontStyle.Bold);

    static GUIStyle NewTextStyle(Font font, FontStyle style) => new GUIStyle
    {
        font = font,
        fontStyle = style,
        alignment = TextAnchor.MiddleCenter,
        clipping = TextClipping.Overflow,
        wordWrap = false
    };

    // ── 계산 ──────────────────────────────────────────────────

    public static Rect Inset(Rect r, float d) => new Rect(r.x + d, r.y + d, r.width - 2 * d, r.height - 2 * d);

    static Rect Scaled(Rect r, float s) =>
        new Rect(r.center.x - r.width * s / 2, r.center.y - r.height * s / 2, r.width * s, r.height * s);

    public static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1;
        return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);
    }

    public static float EaseOutCubic(float x) => 1 - Mathf.Pow(1 - x, 3);

    static void Tint(GUIStyle style, Rect r, Color color)
    {
        var previous = GUI.color;
        GUI.color = color * new Color(1, 1, 1, previous.a);
        style.Draw(r, false, false, false, false);
        GUI.color = previous;
    }
}
