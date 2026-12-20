using System;
using MakingJam.Core;
using MakingJam.Player;
using UnityEditor;
using UnityEngine;

namespace MakingJam.Editor
{
    // 챌린지 모드 규칙 검사: 시간대 순환, 엔딩 등급, 홈 화면 박수 14회, 경과 시간 표기.
    public static class ChallengeLogicChecks
    {
        [MenuItem("Tools/Challenge/Run Logic Checks")]
        public static void Run()
        {
            CheckPhases();
            CheckRanks();
            CheckHiddenClaps();
            CheckClock();
            Debug.Log("Challenge phase, rank, hidden clap and clock checks passed.");
        }

        public static void RunBatch()
        {
            try { Run(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        static void Require(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("Challenge check failed: " + label);
        }

        static void Phase(float elapsed, Round round, int day, string label)
        {
            GameManager.PhaseAt(elapsed, 60, out var r, out int d);
            Require(r == round && d == day, $"{label}: {elapsed}s → {d}일차 {r}");
        }

        static void CheckPhases()
        {
            Phase(0, Round.Morning, 1, "00:00 morning");
            Phase(59.9f, Round.Morning, 1, "00:59 morning");
            Phase(60, Round.Afternoon, 1, "01:00 day");
            Phase(119.9f, Round.Afternoon, 1, "01:59 day");
            Phase(120, Round.Night, 1, "02:00 night");
            Phase(179.9f, Round.Night, 1, "02:59 night");
            Phase(180, Round.Morning, 2, "03:00 day 2 morning");
            Phase(60 * 3 * 99 + 125, Round.Night, 100, "long run");
            float left = GameManager.PhaseAt(75, 60, out _, out _);
            Require(Mathf.Abs(left - 45) < .001f, "phase remaining seconds");
            GameManager.PhaseAt(90, 45, out var custom, out _);
            Require(custom == Round.Night, "inspector phase length");
        }

        static void CheckRanks()
        {
            Require(EndingRanks.Of(GameOutcome.Cleared, 6000) == EndingRank.S, "S at 6,000");
            Require(EndingRanks.Of(GameOutcome.Cleared, 5999) == EndingRank.A, "A below 6,000");
            Require(EndingRanks.Of(GameOutcome.Cleared, 5000) == EndingRank.A, "A at 5,000");
            Require(EndingRanks.Of(GameOutcome.Cleared, 4999) == EndingRank.B, "B below 5,000");
            Require(EndingRanks.Of(GameOutcome.Caught, 9000) == EndingRank.None, "caught has no rank");
            Require(EndingRanks.Of(GameOutcome.RoundFailed, 9000) == EndingRank.None, "round failed has no rank");
        }

        static void CheckHiddenClaps()
        {
            var counter = new HomeClapCounter(ChallengeMode.HiddenClaps, ChallengeMode.HiddenClapTimeout);
            Require(ChallengeMode.HiddenClaps == 14, "14 claps");
            float t = 0;
            for (int i = 1; i <= 13; i++)
                Require(!counter.Clap(t += .4f), "no entry before 14: " + i);
            Require(counter.Count == 13, "13 counted");
            Require(counter.Clap(t += .4f) && counter.Reached, "enter on 14th");
            Require(!counter.Clap(t += .4f), "enter only once");

            counter.Reset();
            for (int i = 0; i < 10; i++) counter.Clap(t += .5f);
            counter.Tick(t + 2.9f);
            Require(counter.Count == 10, "keep within 3 seconds");
            counter.Tick(t + 3.1f);
            Require(counter.Count == 0, "reset after 3 seconds");
            t += 3.1f;
            for (int i = 0; i < 13; i++) counter.Clap(t += 1f);
            Require(!counter.Clap(t += 3.5f) && counter.Count == 1, "late 14th clap starts over");
        }

        static void CheckClock()
        {
            Require(GameManager.Clock(0) == "00:00", "clock zero");
            Require(GameManager.Clock(59.9f) == "00:59", "clock floor");
            Require(GameManager.Clock(205) == "03:25", "clock minutes");
            Require(GameManager.Clock(3725) == "1:02:05", "clock hours");
        }
    }
}
