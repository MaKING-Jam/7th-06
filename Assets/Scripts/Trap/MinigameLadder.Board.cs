using MakingJam.Player;
using UnityEngine;
using C = MinigameColors;
using S = MinigameSkin;

// 사다리 구출 판: 키캡 4개(글자 + 아래 작은 화살표), 칸별 남은 시간, 전체 남은 시간, 흔들리는 사다리와 페인트공
public partial class MinigameLadder
{
    const float KeySize = 76, KeyGap = 20;

    protected override void DrawBoard()
    {
        var card = S.Board("사다리 구출!", "W · A · S · D (방향키도 OK) 를 왼쪽부터 순서대로!", Pop, FlashAmount);
        if (!S.Repaint || sequence.Count < Count) return;

        float left = card.x + 46, top = card.y + 76;
        float row = Count * KeySize + (Count - 1) * KeyGap;
        for (int i = 0; i < Count; i++)
            DrawKey(i, left + i * (KeySize + KeyGap) + KeySize / 2, top);

        var bar = new Rect(left, top + KeySize + 40, row, 16);
        S.TimeBar(bar, isPlaying ? remainingTime / timeLimit : 0);
        float infoY = bar.yMax + 14;
        S.Label(new Rect(left, infoY, row / 2, 22), $"실수 {missCount}", 14,
            missCount > PerfectMisses ? C.Coral : C.Muted, TextAnchor.MiddleLeft);
        S.Label(new Rect(left + row / 2, infoY, row / 2, 22), $"남은 {Mathf.Max(0, TotalSeconds - totalTime):0.0}초", 14,
            C.Muted, TextAnchor.MiddleRight);
        DrawPainter(new Vector2(card.xMax - 92, card.y + 176));
    }

    void DrawKey(int i, float centerX, float top)
    {
        float now = Time.unscaledTime;
        bool done = i < currentIndex;
        bool current = isPlaying && i == currentIndex;
        bool wrong = current && FlashAmount > 0;
        float size = current ? KeySize + 10 : KeySize;
        float bounce = done ? Mathf.Max(0, 1 - (now - pressedAt[i]) / .2f) * 6 : 0;
        var rect = new Rect(centerX - size / 2, top + KeySize / 2 - size / 2 - bounce, size, size);
        var face = done ? C.Mint : wrong ? C.Coral : current ? Color.white : C.Cream;
        var ink = done || wrong ? Color.white : current ? C.Ink : C.Muted;
        int direction = sequence[i];
        S.Key(rect, MoveInput.Letters[direction], face, now - pressedAt[i] < .1f, current ? 40 : 32, ink, current);
        // 키캡 아래에 작은 방향 화살표 (방향키로도 된다)
        S.Arrow(new Vector2(centerX, top + KeySize + 16), 18, MoveInput.ArrowDegrees[direction], current ? C.Ink : C.Muted);
    }

    // 맞힐수록 페인트공이 한 칸씩 내려오고, 틀리면 사다리가 흔들린다.
    void DrawPainter(Vector2 center)
    {
        float now = Time.unscaledTime;
        bool shaking = FlashAmount > 0;
        int frame = shaking ? 1 + (int)(now * 20) % 3 : 0;
        S.Cell(MinigameTextures.Load("Minigame/ladder_states"), 4, frame, center, 200);
        var painter = MinigameTextures.Load(shaking ? "Minigame/painter_b" : "Minigame/painter_a");
        float shake = shaking ? Mathf.Sin(now * 60) * 4 : 0;
        S.Picture(painter, new Vector2(center.x + 4 + shake, center.y - 58 + currentIndex * 24), 74);
    }
}
