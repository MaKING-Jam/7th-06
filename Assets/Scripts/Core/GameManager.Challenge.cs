using System;
using UnityEngine;

namespace MakingJam.Core
{
    // 챌린지 모드 진행: 시간제한·목표 박수 없이 아침 → 낮 → 밤 → 다음 날 아침을 반복한다.
    // 시간대가 바뀌어도 새 라운드가 아니므로 RoundStarted를 보내지 않는다(점수·들킴·쿨타임·사고 유지).
    public sealed partial class GameManager
    {
        [Header("Challenge")]
        [SerializeField, Min(1), Tooltip("챌린지 모드에서 아침·낮·밤 한 시간대의 길이(초)")]
        float challengePhaseSeconds = 60;

        public GameMode Mode { get; private set; }
        // GameManager 참조가 없는 점수판 등에서 읽는다. 씬을 다시 불러오면 Awake에서 Normal로 돌아간다.
        public static GameMode CurrentMode { get; private set; }

        // 챌린지 모드 전체 경과 시간(초)
        public float ElapsedSeconds { get; private set; }
        // 1일차부터 센다.
        public int Day { get; private set; } = 1;
        public float ChallengePhaseSeconds => challengePhaseSeconds;
        // 챌린지 모드에서 시간대가 넘어갈 때만 보낸다: 시간대, 일차
        public event Action<Round, int> ChallengeTimeAdvanced;

        void BeginChallenge()
        {
            ElapsedSeconds = 0;
            Day = 1;
            CurrentRound = Round.Morning;
            RemainingSeconds = challengePhaseSeconds;
            PlayerInfo.roundBase = 0;
            // 새 판 초기화는 시작할 때 한 번만 한다. 라운드 카드는 띄우지 않는다.
            RoundStarted?.Invoke(Round.Morning);
            TimeOfDayChanged?.Invoke(Round.Morning);
            ChallengeTimeAdvanced?.Invoke(Round.Morning, Day);
            player.SetGameLocked(false);
        }

        void TickChallenge()
        {
            ElapsedSeconds += Time.deltaTime;
            RemainingSeconds = PhaseAt(ElapsedSeconds, challengePhaseSeconds, out var round, out int day);
            if (round == CurrentRound && day == Day) return;
            CurrentRound = round;
            Day = day;
            TimeOfDayChanged?.Invoke(round);
            ChallengeTimeAdvanced?.Invoke(round, day);
        }

        // 경과 시간 → 시간대·일차. 00:00~00:59 아침, 01:00 낮, 02:00 밤, 03:00 2일차 아침 …
        // 반환값: 이번 시간대의 남은 초
        public static float PhaseAt(float elapsed, float phaseSeconds, out Round round, out int day)
        {
            float length = Mathf.Max(1f, phaseSeconds);
            int phase = Mathf.FloorToInt(Mathf.Max(0, elapsed) / length);
            round = (Round)(phase % 3);
            day = phase / 3 + 1;
            return (phase + 1) * length - elapsed;
        }

        public static string TimeName(Round round) =>
            round == Round.Morning ? "아침" : round == Round.Afternoon ? "낮" : "밤";

        public static string Clock(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return total >= 3600
                ? $"{total / 3600}:{total / 60 % 60:00}:{total % 60:00}"
                : $"{total / 60:00}:{total % 60:00}";
        }
    }
}
