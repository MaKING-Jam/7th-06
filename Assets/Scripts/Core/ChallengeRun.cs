using MakingJam.NPC;
using UnityEngine;

namespace MakingJam.Core
{
    // 챌린지 한 판의 기록. 구출 성공 횟수를 세고, 끝나면 개인 최고 기록과 비교해 저장한다.
    // 결과 화면 그리기는 Player/ChallengeResultView가 맡는다.
    [DisallowMultipleComponent]
    public sealed class ChallengeRun : MonoBehaviour
    {
        GameManager game;
        NpcTeamBridge bridge;

        public int Rescues { get; private set; }
        public bool HasResult { get; private set; }
        public int FinalScore { get; private set; }
        public int PreviousBest { get; private set; }
        public int Best => Mathf.Max(FinalScore, PreviousBest);
        public bool NewRecord { get; private set; }
        public float SurvivedSeconds { get; private set; }
        public int DayReached { get; private set; }
        public Round TimeReached { get; private set; }

        void Awake()
        {
            game = GetComponent<GameManager>();
            game.RoundStarted += OnRoundStarted;
            game.GameEnded += OnGameEnded;
        }

        void OnDestroy()
        {
            if (game)
            {
                game.RoundStarted -= OnRoundStarted;
                game.GameEnded -= OnGameEnded;
            }
            if (bridge) bridge.RescueEnded -= OnRescueEnded;
        }

        // 챌린지 모드는 시작할 때만 RoundStarted를 보내므로 여기서 한 판 기록을 비운다.
        void OnRoundStarted(Round round)
        {
            if (game.Mode != GameMode.Challenge) return;
            Rescues = 0;
            HasResult = NewRecord = false;
            FinalScore = 0;
            PreviousBest = GameRecords.ChallengeBest;
            Bind();
        }

        // NPC 연결이 GameManager보다 늦게 끝날 수 있어 찾을 때까지 다시 시도한다.
        void Update()
        {
            if (!bridge && game.Mode == GameMode.Challenge && game.State == GameState.Playing) Bind();
        }

        void Bind()
        {
            if (bridge) return;
            bridge = FindFirstObjectByType<NpcTeamBridge>();
            if (bridge) bridge.RescueEnded += OnRescueEnded;
        }

        void OnRescueEnded(NpcQuest quest, NpcTeamBridge.Outcome outcome, int audience, float factor)
        {
            if (game.Mode == GameMode.Challenge && game.State == GameState.Playing &&
                outcome == NpcTeamBridge.Outcome.Player) Rescues++;
        }

        void OnGameEnded()
        {
            if (game.Mode != GameMode.Challenge) return;
            FinalScore = Mathf.Max(0, Mathf.RoundToInt(PlayerInfo.score));
            PreviousBest = GameRecords.ChallengeBest;
            NewRecord = GameRecords.SubmitChallengeScore(FinalScore);
            SurvivedSeconds = game.ElapsedSeconds;
            DayReached = game.Day;
            TimeReached = game.CurrentRound;
            HasResult = true;
        }
    }
}
