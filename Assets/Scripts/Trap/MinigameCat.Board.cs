using UnityEngine;
using C = MinigameColors;
using S = MinigameSkin;

// 고양이 구출 판: 왼쪽은 나무를 오르는 대용, 오른쪽은 횟수·진행 막대·SPACE 키캡·남은 시간
public partial class MinigameCat
{
    protected override void DrawBoard()
    {
        var card = S.Board("고양이 구출!", $"Space 연타로 나무 오르기 · {PerfectSeconds:0.#}초 안에 다 오르면 Perfect", Pop, FlashAmount);
        if (!S.Repaint) return;
        bool hit = Time.unscaledTime - pressedAt < .09f;
        DrawTree(card, Mathf.Clamp01((float)presses / Target), hit);
        DrawCounter(card, hit);
    }

    void DrawTree(Rect card, float progress, bool hit)
    {
        float x = card.x + 110, ground = card.yMax - 26, top = card.y + 78;
        S.Picture(MinigameTextures.Load("Minigame/trunk"), new Vector2(x, (ground + top) / 2), ground - top);
        var cat = MinigameTextures.Load(presses >= Target ? "TrapActors/cat_a" : "TrapActors/cat_b");
        S.Picture(cat, new Vector2(x + 34, top + 26 + Mathf.Sin(Time.unscaledTime * 14) * 1.5f), 50);
        float climbY = Mathf.Lerp(ground - 40, top + 64, progress) - (hit ? 5 : 0);
        S.Picture(MinigameTextures.Load("Minigame/climber"), new Vector2(x - 6, climbY), 66);
    }

    void DrawCounter(Rect card, bool hit)
    {
        float x = card.x + 218, width = card.xMax - 40 - x;
        S.Label(new Rect(x, card.y + 74, width, 34), $"{presses} / {Target}", 30,
            presses >= Target ? C.Mint : C.Ink, TextAnchor.MiddleCenter, true);
        S.Bar(new Rect(x, card.y + 114, width, 30), (float)presses / Target, presses >= Partial ? C.Mint : C.Gold);

        // Good 기준 눈금
        float mark = x + 3 + (width - 6) * Partial / Target;
        S.Fill(new Rect(mark - 1, card.y + 110, 2, 38), C.Navy);
        S.Label(new Rect(mark - 30, card.y + 148, 60, 18), "GOOD", 11, C.Muted);

        S.Key(new Rect(x + width / 2 - 100, card.y + 176, 200, 64), "SPACE", hit ? C.Gold : Color.white, hit, 26,
            null, isGameActive && presses == 0);
        S.Label(new Rect(x, card.yMax - 62, width, 20), $"남은 {Mathf.Max(0, remainingTime):0.0}초", 13, C.Muted, TextAnchor.MiddleRight);
        S.TimeBar(new Rect(x, card.yMax - 38, width, 14), remainingTime / time_limit);
    }
}
