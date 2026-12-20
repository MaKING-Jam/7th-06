using System.Collections.Generic;
using UnityEngine;

// 미니게임 UI 텍스처: 코드로 만드는 판 모양(9분할용)과 Resources 그림 캐시.
public static class MinigameTextures
{
    const int Size = 48;

    static GUIStyle panel, plate, roundFill, roundLine;
    static readonly Texture2D[] arrows = new Texture2D[4];
    static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();

    // 크림색 팔각 판 + 남색 테두리 (HUD와 같은 모양)
    public static GUIStyle Panel => panel ??= Slice(Chamfer(MinigameColors.Paper), 18);
    // 파란 명판
    public static GUIStyle Plate => plate ??= Slice(Chamfer(MinigameColors.Plate), 18);
    // 흰 둥근 사각형 면. GUI.color로 색을 입힌다.
    public static GUIStyle RoundFill => roundFill ??= Slice(Rounded(0), 16);
    // 흰 둥근 사각형 테두리만
    public static GUIStyle RoundLine => roundLine ??= Slice(Rounded(3), 16);
    // 위를 가리키는 흰 화살표
    public static Texture2D Arrow => ArrowTo(0);

    // degrees(0 = 위, 90 = 오른쪽, 180 = 아래, 270 = 왼쪽) 쪽을 가리키는 흰 화살표.
    // OnGUI에서 확대 행렬과 회전을 겹치면 위치가 어긋나므로 방향마다 그림을 따로 만든다.
    public static Texture2D ArrowTo(float degrees)
    {
        int quarter = ((Mathf.RoundToInt(degrees / 90f) % 4) + 4) % 4;
        return arrows[quarter] ? arrows[quarter] : arrows[quarter] = MakeArrow(quarter);
    }

    // Resources에서 한 번만 읽는다. 없으면 null이고 그리는 쪽에서 생략한다.
    public static Texture2D Load(string path)
    {
        if (pictures.TryGetValue(path, out var texture) && texture) return texture;
        return pictures[path] = Resources.Load<Texture2D>(path);
    }

    static GUIStyle Slice(Texture2D texture, int border) => new GUIStyle
    {
        normal = { background = texture },
        border = new RectOffset(border, border, border, border)
    };

    static Texture2D NewTexture() => new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };

    // 모서리를 깎은 팔각 판. d는 팔각형 경계까지의 거리(안쪽이 음수).
    static Texture2D Chamfer(Color fill, int cut = 10, int line = 4)
    {
        var texture = NewTexture();
        float h = Size / 2f - .5f;
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float px = Mathf.Abs(x + .5f - Size / 2f), py = Mathf.Abs(y + .5f - Size / 2f);
            float d = Mathf.Max(px - h, py - h, (px + py - (2 * h - cut)) / 1.41421356f);
            var c = Color.Lerp(fill, MinigameColors.Navy, Mathf.Clamp01(d + line + .5f));
            c.a *= 1 - Mathf.Clamp01(d + .5f);
            texture.SetPixel(x, y, c);
        }
        texture.Apply(false, true);
        return texture;
    }

    // 흰 둥근 사각형. line이 0이면 면, 아니면 그 두께의 테두리만.
    static Texture2D Rounded(float line, float radius = 12)
    {
        var texture = NewTexture();
        float h = Size / 2f;
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float qx = Mathf.Abs(x + .5f - h) - (h - radius), qy = Mathf.Abs(y + .5f - h) - (h - radius);
            float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
            float alpha = 1 - Mathf.Clamp01(d + .5f);
            if (line > 0) alpha *= Mathf.Clamp01(d + line + .5f);
            texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
        }
        texture.Apply(false, true);
        return texture;
    }

    // 굵은 화살표: 삼각형 머리 + 몸통. quarter: 시계 방향 90도 회전 횟수
    static Texture2D MakeArrow(int quarter)
    {
        var texture = NewTexture();
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float px = (x + .5f) / Size - .5f, py = .5f - (y + .5f) / Size; // py: 위가 음수
            // 픽셀을 반대로 돌려서 위쪽 화살표 모양에 대 본다.
            float u = px, w = py;
            for (int i = 0; i < quarter; i++) (u, w) = (w, -u);
            float v = w + .5f; // v: 0 = 위
            bool head = v >= .08f && v <= .55f && Mathf.Abs(u) <= (v - .08f) * .95f;
            bool shaft = v > .5f && v <= .92f && Mathf.Abs(u) <= .12f;
            texture.SetPixel(x, y, new Color(1, 1, 1, head || shaft ? 1 : 0));
        }
        texture.Apply(false, true);
        return texture;
    }
}
