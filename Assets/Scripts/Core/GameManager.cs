using System;
using MakingJam.NPC;
using MakingJam.Player;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace MakingJam.Core
{
    public enum GameState { Ready, Playing, Finished }
    public enum Round { Morning, Afternoon, Night }
    // 게임이 끝난 이유: 세 라운드 통과 / 라운드 박수 1,000 미달 / 세 번 들킴
    public enum GameOutcome { Cleared, RoundFailed, Caught }

    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField, Min(1)] float morningSeconds = 180;
        [SerializeField, Min(1)] float afternoonSeconds = 180;
        [SerializeField, Min(1)] float nightSeconds = 180;

        [SerializeField] EndingScene ending;

        public GameState State { get; private set; }
        public Round CurrentRound { get; private set; }
        public float RemainingSeconds { get; private set; }
        public GameOutcome Outcome { get; private set; }
        // 끝난 라운드에서 모은 박수 (종료 화면 표시용)
        public int LastRoundScore { get; private set; }
        public event Action<Round> RoundStarted;
        public event Action GameEnded;

        Vector2 spawn;
        RoundCutscene cutscene;

        public NpcTeamBridge npc;

        void Awake()
        {
            spawn = player.transform.position;
            gameObject.AddComponent<GameAudio>();
            cutscene = gameObject.AddComponent<RoundCutscene>();
            player.SetGameLocked(true);
        }

        public void StartGame()
        {
            if (State == GameState.Playing) return;
            player.GetComponent<Rigidbody2D>().position = spawn;
            State = GameState.Playing;
            PlayerInfo.Reset();

            BeginRound(Round.Morning, morningSeconds);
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
        }

        void Update()
        {
            if (State != GameState.Playing) return;
            if (cutscene.Active)
            {
                cutscene.Tick();
                if (!cutscene.Active) player.SetGameLocked(false);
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
            cutscene.Stop();
            State = GameState.Finished;
            RemainingSeconds = 0;
            player.SetGameLocked(true);
            GameEnded?.Invoke();

            int ending_id = GetGrade();

            ending.ShowEnding(ending_id);
        }

        public int GetGrade()
        {
            if (npc.Strikes >= 3)
            {
                if (CurrentRound == Round.Morning) return 4;
                else if (CurrentRound == Round.Afternoon) return 5;
                else return 6;
            }
            if (State != GameState.Finished || Outcome == GameOutcome.RoundFailed) return 3;

            if (PlayerInfo.score >= 6000) return 0;
            else if (PlayerInfo.score >= 5000) return 1;
            else return 2;
        }
    }
}
