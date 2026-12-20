using UnityEngine;
using C = MinigameColors;
using S = MinigameSkin;

// 풍선 잡기 판: 가운데 하늘 칸(풍선·손·Good 높이 띠), 왼쪽 SPACE 키캡, 오른쪽 우는 아이
public partial class MinigameBalloon
{
    bool Caught => !isPlaying && result != null && result != RescueResult.Miss;

    protected override void DrawBoard()
    {
        var card = S.Board("풍선 잡기!", Hint, Pop, FlashAmount);
        if (!S.Repaint) return;
        DrawSky(new Rect(card.x + 150, card.y + 64, 280, card.height - 86));
        DrawKid(card);
        DrawKey(card);
    }

    string Hint => !isPlaying ? (Caught ? "잡았다!" : "놓쳤다!") :
        !Ready ? "준비..." :
        holding ? "손이 풍선 높이에 닿으면 Space를 떼요!" :
        tries > 0 ? "한 번 더! 손이 풍선과 겹칠 때 떼요" : "Space를 꾹 눌러 손을 뻗어요";

    void DrawSky(Rect sky)
    {
        float now = Time.unscaledTime;
        S.Round(sky, C.Sky, true);
        float Y(float height) => Mathf.Lerp(sky.yMax - 22, sky.y + 26, Mathf.Clamp01(height));

        // 잡았으면 풍선이 손 높이에 멈춘다. Good 높이 띠와 점선이 풍선을 따라다닌다.
        float balloon = Caught ? handHeight : BalloonHeight;
        float by = Y(balloon);
        float band = Mathf.Abs(Y(balloon + successTolerance[1]) - by);
        S.Fill(new Rect(sky.x + 4, by - band, sky.width - 8, band * 2), C.Mint.WithAlpha(.22f));
        for (float x = sky.x + 10; x < sky.xMax - 10; x += 16)
            S.Fill(new Rect(x, by - 1, 8, 2), C.Mint);
        S.Picture(MinigameTextures.Load("TrapActors/balloon"), new Vector2(sky.center.x + 50 + Mathf.Sin(now * 2f) * 10, by + 14), 70);

        // 아래에서 뻗어 올라오는 팔
        float hy = Y(handHeight), hx = sky.center.x - 40;
        S.Fill(new Rect(hx - 9, hy + 18, 18, sky.yMax - hy - 20), C.Sleeve);
        S.Picture(MinigameTextures.Load("Minigame/reach"), new Vector2(hx + 8, hy + 6), 60);
        S.Fill(new Rect(hx - 30, hy - 1, 90, 3), C.Coral);
    }

    void DrawKid(Rect card)
    {
        bool sobbing = FlashAmount > 0 || Time.unscaledTime * 2 % 2 > 1;
        string picture = Caught ? "TrapActors/kid" : sobbing ? "TrapActors/cry_b" : "TrapActors/cry_a";
        S.Picture(MinigameTextures.Load(picture), new Vector2(card.xMax - 80, card.yMax - 80), 104);
    }

    void DrawKey(Rect card)
    {
        bool pressed = isPlaying && holding;
        S.Label(new Rect(card.x + 16, card.yMax - 118, 124, 20), pressed ? "누르는 중" : "꾹 누르기", 13, C.Muted);
        S.Key(new Rect(card.x + 22, card.yMax - 92, 112, 58), "SPACE", pressed ? C.Gold : Color.white,
            pressed, 20, null, isPlaying && Ready && !holding);
    }
}
