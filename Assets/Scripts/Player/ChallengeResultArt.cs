using MakingJam.Core;
using UnityEngine;

namespace MakingJam.Player
{
    // 계속 나대용 결과 화면 배경. 최종 박수에 따라 세 그림 중 하나를 고르고, 기록은 그림 속 노란 판 안에 쓴다.
    // 좌표는 그림을 960×540에 꽉 채웠을 때 기준(결과 화면은 이를 줄인 카드로 그린다).
    // 세 그림 모두 판 안쪽이 같은 자리이고, 나대용의 손이 판 오른쪽 위를 잡고 있다.
    sealed class ChallengeResultArt
    {
        public readonly string Picture;
        public readonly Rect Board;
        // 판 오른쪽 위 손가락이 끝나는 x. 이름표·NEW RECORD는 그 앞에서 끝낸다.
        public readonly float TopRight;
        // 기록 줄(개인 최고 등)의 오른쪽 끝. 자랑 그림은 손가락 끝이 판 오른쪽 아래를 덮는다.
        public readonly float RowsRight;

        ChallengeResultArt(string picture, float rowsRight = 0)
        {
            Picture = picture;
            Board = PaintedBoard;
            TopRight = HandLeft;
            RowsRight = rowsRight > 0 ? rowsRight : Board.xMax;
        }

        // 그림 원본에서 잰 판 안쪽(크림색) 영역과, 판 위쪽을 잡은 손가락의 왼쪽 끝
        static readonly Rect PaintedBoard = new Rect(44, 115, 566, 238);
        const float HandLeft = 512;

        static readonly ChallengeResultArt Low = new ChallengeResultArt("Challenge/result_low");
        static readonly ChallengeResultArt Mid = new ChallengeResultArt("Challenge/result_mid");
        static readonly ChallengeResultArt Brag = new ChallengeResultArt("Challenge/result_high", 514);

        public static ChallengeResultArt For(int claps) =>
            claps >= ChallengeMode.BragClaps ? Brag : claps >= ChallengeMode.MidClaps ? Mid : Low;
    }
}
