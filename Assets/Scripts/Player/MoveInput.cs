using UnityEngine;

namespace MakingJam.Player
{
    // 이동 키: W·A·S·D와 방향키 둘 다. 순서는 W, A, S, D (게임 방법 키캡 순서).
    public static class MoveInput
    {
        public const int Count = 4;
        public const int Up = 0, Left = 1, Down = 2, Right = 3;

        public static readonly string[] Letters = { "W", "A", "S", "D" };
        // 화살표 그림 회전(도): 0 = 위, 90 = 오른쪽
        public static readonly float[] ArrowDegrees = { 0, 270, 180, 90 };

        static readonly KeyCode[] LetterKeys = { KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D };
        static readonly KeyCode[] ArrowKeys = { KeyCode.UpArrow, KeyCode.LeftArrow, KeyCode.DownArrow, KeyCode.RightArrow };

        public static bool Held(int index) => Input.GetKey(LetterKeys[index]) || Input.GetKey(ArrowKeys[index]);

        public static bool Pressed(int index) => Input.GetKeyDown(LetterKeys[index]) || Input.GetKeyDown(ArrowKeys[index]);

        public static bool AnyHeld => Held(Up) || Held(Left) || Held(Down) || Held(Right);

        // 이번 프레임에 눌린 방향. 없으면 -1
        public static int PressedIndex()
        {
            for (int i = 0; i < Count; i++)
                if (Pressed(i)) return i;
            return -1;
        }
    }
}
