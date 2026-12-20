namespace MakingJam.Core
{
    // Normal: 아침·낮·밤 세 라운드. Challenge: 시간제한 없이 세 번 들킬 때까지 박수를 모은다.
    public enum GameMode { Normal, Challenge }

    // 챌린지 모드의 이름과 규칙 수치. 화면에 보이는 이름은 DisplayName 한 곳에서 바꾼다.
    public static class ChallengeMode
    {
        // 화면에 보이는 이름. 조사를 붙이면 어색하니 문장에서는 따옴표로 감싸 쓴다.
        public const string DisplayName = "계속 나대용";
        // 저장 키·파일 이름에 쓰는 내부 식별자. 바꾸면 기존 기록을 못 읽으니 그대로 둔다.
        public const string Id = "Challenge";

        // 진입 확인창과 히든 루트 문구
        public const string ConfirmTitle = DisplayName + "?";
        public const string ConfirmSubtitle = "시간제한 없는 무한 모드";
        public const string ConfirmRules = "시간은 무제한! 세 번 들키면 끝!";
        public const string EnterLabel = "나대기";
        public const string CancelLabel = "자중하기";
        public const string DiscoveryTitle = "14번이나 쳤다고?!";
        public const string DiscoveryCaption = "숨겨진 '" + DisplayName + "' 발견!";
        // 엔딩의 잠긴 버튼 안내와 그 밑의 히든 루트 암시(시작 화면에서 박수 14번)
        public const string LockedNotice = "S급을 달성하면 열려요!";
        public const string HiddenHint = "막이 오르기 전에도 박수를…?";

        // 결과 화면 그림 구간: 3,000 미만 '이럴 거면 왜 나대용?', 6,000 미만 '오~ 좀 나대용?', 그 이상 고득점 자랑
        public const int MidClaps = 3000, BragClaps = 6000;

        public const int MaxStrikes = 3;
        // 홈 화면 히든 루트: 박수 유도 창에서 보너스가 가득 차는 횟수에서 따온 숫자
        public const int HiddenClaps = 14;
        // 마지막 박수 뒤 이 시간 동안 다음 박수가 없으면 처음부터 다시 센다.
        public const float HiddenClapTimeout = 3f;
    }
}
