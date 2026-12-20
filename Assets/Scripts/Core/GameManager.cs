using System;
using MakingJam.NPC;
using MakingJam.Player;
using UnityEngine;

namespace MakingJam.Core
{
    public enum GameState { Ready, Playing, Finished }
    public enum Round { Morning, Afternoon, Night }
    // 게임이 끝난 이유: 세 라운드 통과 / 라운드 박수 1,000 미달 / 세 번 들킴
    public enum GameOutcome { Cleared, RoundFailed, Caught }

    public sealed partial class GameManager : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField, Min(1)] float morningSeconds = 180;
        [SerializeField, Min(1)] float afternoonSeconds = 180;
        [SerializeField, Min(1)] float nightSeconds = 180;

        [SerializeField] EndingScene ending;
        public EndingScene Ending => ending;

        public GameState State { get; private set; }
        public Round CurrentRound { get; private set; }
        public float RemainingSeconds { get; private set; }
        public GameOutcome Outcome { get; private set; }
        // 끝난 라운드에서 모은 박수 (종료 화면 표시용)
        public int LastRoundScore { get; private set; }
        // 일반 모드 엔딩 등급. 세 라운드를 마치지 못했거나 챌린지 모드면 None.
        public EndingRank Rank { get; private set; }
        // 새 라운드(새 판) 시작: 받는 쪽에서 사고·증거·쿨타임 등을 초기화한다.
        // 챌린지 모드에서는 시작할 때 한 번만 보내고, 이후 시간대가 바뀔 때는 보내지 않는다.
        public event Action<Round> RoundStarted;
        // 배경·조명·BGM처럼 시간대에 따라 바뀌는 환경만 바꾼다. 두 모드 모두 보내며 플레이 상태는 건드리지 않는다.
        public event Action<Round> TimeOfDayChanged;
        public event Action GameEnded;

        Vector2 spawn;
        RoundCutscene cutscene;

        public NpcTeamBridge npc;

        void Awake()
        {
            spawn = player.transform.position;
            CurrentMode = GameMode.Normal;
            gameObject.AddComponent<GameAudio>();
            cutscene = gameObject.AddComponent<RoundCutscene>();
            gameObject.AddComponent<ChallengeRun>();
            player.SetGameLocked(true);
        }

        public void StartGame() => StartGame(GameMode.Normal);

        public void StartGame(GameMode mode)
        {
            if (State == GameState.Playing) return;
            player.GetComponent<Rigidbody2D>().position = spawn;
            State = GameState.Playing;
            Mode = CurrentMode = mode;
            Rank = EndingRank.None;
            PlayerInfo.Reset();

            if (mode == GameMode.Challenge) BeginChallenge();
            else BeginRound(Round.Morning, morningSeconds);
        }

        // passedScore: 지난 라운드에서 넘긴 박수. 라운드 카드에 "1,000 돌파" 도장으로 보여 준다.
        void BeginRound(Round round, float seconds, int passedScore = -1)
        {
            CurrentRound = round;
            RemainingSeconds = Mathf.Max(1f, seconds);
            PlayerInfo.roundBase = PlayerInfo.score;
            player.SetGameLocked(true);
            cutscene.Show(round, passedScore);
            RoundStarted?.Invoke(round);
            TimeOfDayChanged?.Invoke(round);
        }

        void Update()
        {
            if (MakingJam.Player.PlayerSandbox.Paused) return;
            if (State != GameState.Playing) return;
            if (cutscene.Active)
            {
                cutscene.Tick();
                if (!cutscene.Active) player.SetGameLocked(false);
                return;
            }
            if (Mode == GameMode.Challenge)
            {
                TickChallenge();
                return;
            }
            RemainingSeconds -= Time.deltaTime;
            if (RemainingSeconds > 0) return;
            FinishRound();
        }

        // 시간이 끝났을 때 이번 라운드 박수가 1,000을 넘었으면 다음 라운드, 아니면 실패로 끝난다.
        void FinishRound()
        {
            LastRoundScore = (int)PlayerInfo.RoundScore;
            if (LastRoundScore < PlayerInfo.RoundGoal)
            {
                EndGame(GameOutcome.RoundFailed);
                return;
            }
            switch (CurrentRound)
            {
                case Round.Morning:
                    BeginRound(Round.Afternoon, afternoonSeconds, LastRoundScore);
                    break;
                case Round.Afternoon:
                    BeginRound(Round.Night, nightSeconds, LastRoundScore);
                    break;
                case Round.Night:
                    EndGame(GameOutcome.Cleared);
                    break;
            }
        }

        public void EndGame() => EndGame(GameOutcome.Caught);

        void EndGame(GameOutcome outcome)
        {
            if (State != GameState.Playing) return;
            Outcome = outcome;
            if (Mode == GameMode.Normal)
            {
                Rank = EndingRanks.Of(outcome, PlayerInfo.score);
                if (Rank == EndingRank.S) GameRecords.UnlockChallenge();
            }
            cutscene.Stop();
            State = GameState.Finished;
            RemainingSeconds = 0;
            player.SetGameLocked(true);
            GameEnded?.Invoke();

            // 챌린지 모드는 S/A/B 엔딩 대신 전용 결과 화면(ChallengeResultView)을 쓴다.
            if (Mode == GameMode.Normal && ending) ending.ShowEnding(GetGrade(), npc ? npc.Strikes : 0);
        }

        // 엔딩 패널 번호: 0~2 S·A·B급, 3 라운드 실패(평범한 시민), 4~6 아침·낮·밤에 세 번 들켜 검거
        public int GetGrade() => Outcome switch
        {
            GameOutcome.Caught => 4 + (int)CurrentRound,
            GameOutcome.Cleared => Rank == EndingRank.S ? 0 : Rank == EndingRank.A ? 1 : 2,
            _ => 3,
        };
    }
}
