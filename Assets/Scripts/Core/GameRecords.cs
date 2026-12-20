using UnityEngine;

namespace MakingJam.Core
{
    // 일반 모드 엔딩 등급. None은 라운드 실패·세 번 들킴처럼 세 라운드를 마치지 못한 경우.
    public enum EndingRank { None, S, A, B }

    public static class EndingRanks
    {
        // README·기획안(2026-12-19)과 feat/ending 브랜치의 GetGrade()와 같은 기준
        public const int SScore = 6000, AScore = 5000;

        public static EndingRank Of(GameOutcome outcome, float totalScore)
        {
            if (outcome != GameOutcome.Cleared) return EndingRank.None;
            return totalScore >= SScore ? EndingRank.S : totalScore >= AScore ? EndingRank.A : EndingRank.B;
        }

        public static string Title(EndingRank rank) => rank switch
        {
            EndingRank.S => "S급 관종",
            EndingRank.A => "A급 관종",
            EndingRank.B => "B급 관종",
            _ => ""
        };
    }

    // 브라우저(WebGL은 IndexedDB)에 남기는 기록. 일반 모드와 챌린지 모드 키를 나눠 둔다.
    public static class GameRecords
    {
        const string NormalSRankKey = "Normal.SRankCleared";
        const string ChallengeBestKey = ChallengeMode.Id + ".BestClaps";

        // 일반 모드에서 S급을 한 번이라도 달성했는지. 홈 화면 챌린지 버튼은 이것으로만 열린다.
        public static bool ChallengeUnlocked => PlayerPrefs.GetInt(NormalSRankKey, 0) == 1;

        public static int ChallengeBest => PlayerPrefs.GetInt(ChallengeBestKey, 0);

        public static void UnlockChallenge()
        {
            if (ChallengeUnlocked) return;
            PlayerPrefs.SetInt(NormalSRankKey, 1);
            PlayerPrefs.Save();
        }

        // 반환값: 최고 기록을 넘어 새로 저장했으면 true
        public static bool SubmitChallengeScore(int score)
        {
            if (score <= ChallengeBest) return false;
            PlayerPrefs.SetInt(ChallengeBestKey, score);
            PlayerPrefs.Save();
            return true;
        }
    }
}
