namespace MakingJam.Core
{
    // Normal: 아침·낮·밤 세 라운드. Challenge: 시간제한 없이 세 번 들킬 때까지 박수를 모은다.
    public enum GameMode { Normal, Challenge }

    // 챌린지 모드의 이름과 규칙 수치. 정식 명칭이 정해지면 DisplayName만 바꾸면 된다.
    public static class ChallengeMode
    {
        // 화면에 보이는 이름(가칭)
        public const string DisplayName = "챌린지 모드";
        // 저장 키·파일 이름에 쓰는 내부 식별자. 바꾸면 기존 기록을 못 읽으니 그대로 둔다.
        public const string Id = "Challenge";

        public const int MaxStrikes = 3;
        // 홈 화면 히든 루트: 박수 유도 창에서 보너스가 가득 차는 횟수에서 따온 숫자
        public const int HiddenClaps = 14;
        // 마지막 박수 뒤 이 시간 동안 다음 박수가 없으면 처음부터 다시 센다.
        public const float HiddenClapTimeout = 3f;
    }
}
