using UnityEngine;
using C = MinigameColors;
using S = MinigameSkin;

namespace MakingJam.NPC
{
    // 바나나 구출: 왕복하는 막대를 가운데 노란 구간에서 Space로 멈춘다. 다른 구출 미니게임과 같은 판을 쓴다.
    public sealed partial class NpcTeamBridge
    {
        // 프로토타입처럼 넉넉하게: 노란 구간 = 가운데 ±0.2, 한가운데 ±0.07이면 PERFECT 컷인
        const float TimingSpeed = 1.5f, TimingGood = .2f, TimingPerfect = .07f, TimingSeconds = 4f;

        float TimingElapsed => (bananaGrade == null ? Time.time : gradedAt) - startedAt;
        float TimingPosition => Mathf.PingPong(TimingElapsed * TimingSpeed, 1);

        void DrawTimingBoard()
        {
            S.Begin();
            try
            {
                float elapsed = TimingElapsed;
                var card = S.Board("바나나 구출!", "막대가 노란 구간에 올 때 Space! 한가운데면 Perfect", Mathf.Clamp01(elapsed / .22f));
                if (!S.Repaint) return;
                var lane = new Rect(card.x + 50, card.y + 120, card.width - 100, 48);
                DrawTimingLane(lane);
                bool held = Input.GetKey(KeyCode.Space);
                S.Key(new Rect(card.center.x - 80, lane.yMax + 28, 160, 56), "SPACE", held ? C.Gold : Color.white, held, 22, null, true);
                S.TimeBar(new Rect(card.x + 40, card.yMax - 36, card.width - 80, 14), Mathf.Clamp01(1 - elapsed / TimingSeconds));
                if (bananaGrade != null)
                    S.Stamp(new Vector2(card.xMax - 92, card.y + 62), bananaGrade, Time.time - gradedAt);
            }
            finally
            {
                S.End();
            }
        }

        void DrawTimingLane(Rect lane)
        {
            S.Round(lane, C.Track, true);
            var inner = S.Inset(lane, 6);
            float good = inner.width * TimingGood * 2, perfect = inner.width * TimingPerfect * 2;
            S.Round(new Rect(inner.center.x - good / 2, inner.y, good, inner.height), C.Gold);
            S.Round(new Rect(inner.center.x - perfect / 2, inner.y + 4, perfect, inner.height - 8), C.PaleGold);
            float x = inner.x + inner.width * TimingPosition;
            S.Round(new Rect(x - 6, lane.y - 12, 12, lane.height + 24), C.Navy);
            S.Round(new Rect(x - 3, lane.y - 9, 6, lane.height + 18), Color.white);
            if (bananaIcon) S.Picture(bananaIcon, new Vector2(x, lane.y - 28), 30);
        }
    }
}
