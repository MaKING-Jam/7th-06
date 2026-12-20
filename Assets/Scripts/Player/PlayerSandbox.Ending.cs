using MakingJam.Ending;

namespace MakingJam.Player
{
    // 게임이 끝난 뒤 화면과의 연결. 일반 모드 엔딩(EndingScene)의 버튼이 씬을 다시 읽게 하고,
    // 챌린지 모드는 전용 결과 화면(ChallengeResultView)을 붙인다.
    public sealed partial class PlayerSandbox
    {
        void Awake()
        {
            gameObject.AddComponent<ChallengeResultView>().Bind(this);
            if (game && game.Ending)
                game.Ending.Bind(new EndingActions
                {
                    Home = ReturnToTitle,
                    Retry = RetryGame,
                    // 계속 나대용은 다른 진입 경로와 같이 확인창을 거친다.
                    Challenge = () => ChallengeConfirm.Show(StartChallenge),
                });
        }
    }
}
