using MakingJam.Core;
using UnityEngine;

namespace MakingJam.NPC
{
    // 챌린지 모드 전용 표시: 시계 아래 일차 명판과 시간대가 바뀔 때의 짧은 안내.
    // 시간대 변경은 새 라운드가 아니므로 여기서는 낮 주민 수만 바꾸고 다른 상태는 건드리지 않는다.
    public sealed partial class NpcTeamBridge
    {
        const float BannerSeconds = 2.4f;
        string banner;
        float bannerUntil;

        void OnChallengeTime(Round round, int day)
        {
            director.ShiftAfternoon(round == Round.Afternoon);
            string time = $"{day}일차 {GameManager.TimeName(round)}";
            banner = day == 1 && round == Round.Morning ? $"{ChallengeMode.DisplayName} · {time}" : time;
            bannerUntil = Time.time + BannerSeconds;
            if (day > 1 || round != Round.Morning) GameAudio.Play("s53_notify_1", .23f);
        }

        void DrawChallengeHud()
        {
            if (game.Mode != GameMode.Challenge) return;
            // 시계 판(리본 81 + 시간 71) 바로 아래. HUD 배율 좌표를 960×540 가상 좌표로 바꾼다.
            float y = (Top + 81 + 71) * HudScale * Height / Screen.height + 4;
            var plate = Note(Width / 2, y, $"{game.Day}일차", Tone.Plate, 140, 13, compact: true);
            float remaining = bannerUntil - Time.time;
            if (remaining <= 0 || string.IsNullOrEmpty(banner)) return;
            var tint = GUI.color;
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01(remaining / .4f) * Mathf.Clamp01((BannerSeconds - remaining) / .2f));
            Note(Width / 2, plate.yMax + 6, banner, Tone.Info, 360, 18);
            GUI.color = tint;
        }
    }
}
