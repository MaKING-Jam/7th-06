using System.Collections.Generic;
using UnityEngine;
using C = MinigameColors;
using S = MinigameSkin;

// 박수 유도 창: Space를 누를 때마다 양손이 맞부딪히고(스파크), 작은 박수 아이콘이 떠오르며 횟수가 통통 튄다.
public sealed class ClapBoard
{
    const float ClapSeconds = .2f, FloatSeconds = .9f, HandHeight = 168;

    struct Floater
    {
        public float Born, X, Drift, Spin;
    }

    readonly List<Floater> floaters = new List<Floater>();
    string result;
    float multiplier, openedAt, clapAt = -1;

    public void Open(string grade, float factor)
    {
        result = string.IsNullOrEmpty(grade) ? RescueResult.Miss : grade;
        multiplier = factor;
        openedAt = Time.unscaledTime;
        clapAt = -1;
        floaters.Clear();
    }

    public void Clap()
    {
        clapAt = Time.unscaledTime;
        for (int i = 0; i < 2; i++)
            floaters.Add(new Floater
            {
                Born = clapAt,
                X = Random.Range(-1f, 1f),
                Drift = Random.Range(-18f, 18f),
                Spin = Random.Range(-25f, 25f)
            });
    }

    // bonus: 지금까지의 선동 보너스 비율 (0.25 = +25%)
    public void Draw(int claps, float timeLeft, float bonus)
    {
        if (Screen.height <= 0) return;
        GUI.depth = -10;
        S.Begin();
        try
        {
            var card = S.Board("박수 유도!", "지금이야! Space 연타로 관객의 박수를 끌어내요",
                Mathf.Clamp01((Time.unscaledTime - openedAt) / .22f));
            if (!S.Repaint) return;
            var center = new Vector2(card.center.x - 10, card.y + 170);
            DrawGrade(card);
            DrawHands(center);
            DrawFloaters(center);
            DrawCount(card, claps, bonus);
            DrawKey(card, claps);
            S.TimeBar(new Rect(card.x + 40, card.yMax - 36, card.width - 80, 14), timeLeft);
        }
        finally
        {
            S.End();
        }
    }

    // 0 = 방금 맞부딪힘, 1 = 다 벌어짐
    float ClapPhase => clapAt < 0 ? 1 : Mathf.Clamp01((Time.unscaledTime - clapAt) / ClapSeconds);

    void DrawGrade(Rect card)
    {
        var chip = new Rect(card.x + 22, card.y + 64, 150, 34);
        S.Round(chip, C.Of(result), true);
        S.Label(chip, $"{result.ToUpperInvariant()} ×{multiplier:0.#}", 17, Color.white, TextAnchor.MiddleCenter, true);
    }

    // 양손이 가운데로 모였다가 벌어진다. 맞닿는 순간 살짝 눌리고 위로 튄다. 한동안 안 치면 살랑인다.
    void DrawHands(Vector2 center)
    {
        var hand = MinigameTextures.Load("Minigame/hand_right");
        if (!hand) return;
        float now = Time.unscaledTime, phase = ClapPhase;
        float open = S.EaseOutCubic(phase);
        float idle = clapAt < 0 || now - clapAt > .5f ? Mathf.Sin(now * 5f) * 5f : 0;
        float halfWidth = HandHeight * hand.width / hand.height / 2;
        float gap = Mathf.Lerp(halfWidth * .82f, halfWidth + 44, open) + idle;
        float tilt = Mathf.Lerp(0, 14, open);
        float impact = phase < .35f ? 1 - phase / .35f : 0;
        float height = HandHeight * (1 + impact * .06f);
        float y = center.y - impact * 6;
        S.Picture(hand, new Vector2(center.x - gap, y), height, 1, true, -tilt);
        S.Picture(hand, new Vector2(center.x + gap, y), height, 1, false, tilt);

        if (clapAt < 0 || phase >= 1) return;
        var burst = MinigameTextures.Load("Minigame/clap_burst");
        float size = 70 * (.8f + phase * .5f);
        var spread = new Vector2(52 + phase * 16, -70 - phase * 10);
        S.Picture(burst, center + spread, size, 1 - phase);
        S.Picture(burst, center + new Vector2(-spread.x, spread.y), size, 1 - phase, true);
    }

    void DrawFloaters(Vector2 center)
    {
        var icon = MinigameTextures.Load("Minigame/clap_motion");
        float now = Time.unscaledTime;
        floaters.RemoveAll(f => now - f.Born >= FloatSeconds);
        if (!icon) return;
        foreach (var f in floaters)
        {
            float t = (now - f.Born) / FloatSeconds;
            var at = new Vector2(center.x + f.X * 150 + f.Drift * t, center.y + 40 - t * 120);
            S.Cell(icon, 2, (int)(t * 6) % 2, at, 34 * (1 - t * .3f), 1 - t, f.Spin * t);
        }
    }

    void DrawCount(Rect card, int claps, float bonus)
    {
        float bump = clapAt >= 0 ? Mathf.Max(0, 1 - (Time.unscaledTime - clapAt) / .15f) : 0;
        var area = new Rect(card.xMax - 170, card.y + 118, 150, 70);
        var matrix = GUI.matrix;
        GUIUtility.ScaleAroundPivot(Vector2.one * (1 + bump * .25f), area.center);
        S.Label(area, claps.ToString(), 54, claps > 0 ? C.Gold : C.Muted, TextAnchor.MiddleCenter, true, true);
        GUI.matrix = matrix;
        S.Label(new Rect(area.x, area.yMax - 4, area.width, 22), "번 짝짝!", 15, C.Ink);
        S.Label(new Rect(area.x, area.yMax + 18, area.width, 22), $"박수 +{bonus * 100:0}%", 16,
            bonus > 0 ? C.Gold : C.Muted, TextAnchor.MiddleCenter, true);
    }

    static void DrawKey(Rect card, int claps)
    {
        bool held = Input.GetKey(KeyCode.Space);
        S.Key(new Rect(card.x + 26, card.y + 160, 130, 62), "SPACE", held ? C.Gold : Color.white, held, 22, null, claps == 0);
        S.Label(new Rect(card.x + 26, card.y + 226, 130, 20), "연타!", 14, C.Muted);
    }
}
