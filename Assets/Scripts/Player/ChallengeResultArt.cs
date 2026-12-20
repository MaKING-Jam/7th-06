using MakingJam.Core;
using UnityEngine;

namespace MakingJam.Player
{
    // 계속 나대용 결과 화면 배경. 최종 박수에 따라 세 그림 중 하나를 깔고, 기록은 Board 안에 쓴다.
    // 좌표는 960×540 가상 화면 기준. 낮은 점수·자랑 그림에는 노란 판이 그려져 있어 그 안쪽 크림색 영역을 쓰고,
    // 달리기 그림에는 판이 없으므로 같은 모양의 판을 하늘 쪽에 직접 그린다.
    sealed class ChallengeResultArt
    {
        public readonly string Picture;
        public readonly Rect Board;
        public readonly bool DrawsBoard;
        // 버튼 줄 왼쪽 위. 인물·말풍선을 가리지 않는 빈 곳에 둔다.
        public readonly Vector2 Buttons;

        ChallengeResultArt(string picture, Rect board, bool drawsBoard, Vector2 buttons)
        {
            Picture = picture;
            Board = board;
            DrawsBoard = drawsBoard;
            Buttons = buttons;
        }

        // 그림 원본 1672×941에서 판 안쪽은 x 76~1063, y 200~616. 오른쪽 끝은 손가락이 덮으므로 기록은 그 앞까지만 쓴다.
        static readonly Rect PaintedBoard = new Rect(44, 115, 476, 238);
        // 말풍선(낮은 점수)과 사람들 사이, 판 바로 아래
        static readonly Vector2 UnderBoard = new Vector2(44, 446);

        static readonly ChallengeResultArt Low = new ChallengeResultArt("Challenge/result_low", PaintedBoard, false, UnderBoard);
        // 달리는 나대용 왼쪽 하늘에 판을, 왼쪽 아래 빈 보도에 버튼을 둔다.
        static readonly ChallengeResultArt Run =
            new ChallengeResultArt("Challenge/result_run", new Rect(26, 22, 420, 236), true, new Vector2(26, 466));
        static readonly ChallengeResultArt Brag = new ChallengeResultArt("Challenge/result_high", PaintedBoard, false, UnderBoard);

        public static ChallengeResultArt For(int claps) =>
            claps >= ChallengeMode.BragClaps ? Brag : claps >= ChallengeMode.RunClaps ? Run : Low;
    }
}
