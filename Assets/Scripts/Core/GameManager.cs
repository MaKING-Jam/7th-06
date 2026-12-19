using System;
using MakingJam.Player;
using UnityEngine;

namespace MakingJam.Core
{
    public enum GameState { Ready, Playing, Finished }
    public enum Round { Morning, Afternoon, Night }

    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField, Min(1)] float morningSeconds = 60;
        [SerializeField, Min(1)] float afternoonSeconds = 60;
        [SerializeField, Min(1)] float nightSeconds = 60;

        public GameState State { get; private set; }
        public Round CurrentRound { get; private set; }
        public float RemainingSeconds { get; private set; }
        public event Action<Round> RoundStarted;
        public event Action GameEnded;

        Vector2 spawn;
        RoundCutscene cutscene;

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

            BeginRound(Round.Morning, morningSeconds);
        }

        void BeginRound(Round round, float seconds)
        {
            CurrentRound = round;
            RemainingSeconds = Mathf.Max(1f, seconds);
            player.SetGameLocked(true);
            cutscene.Show(round);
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

            switch (CurrentRound)
            {
                case Round.Morning:
                    BeginRound(Round.Afternoon, afternoonSeconds);
                    break;
                case Round.Afternoon:
                    BeginRound(Round.Night, nightSeconds);
                    break;
                case Round.Night:
                    EndGame();
                    break;
            }
        }

        public void EndGame()
        {
            if (State != GameState.Playing) return;
            cutscene.Stop();
            State = GameState.Finished;
            RemainingSeconds = 0;
            player.SetGameLocked(true);
            GameEnded?.Invoke();
        }
    }
}
