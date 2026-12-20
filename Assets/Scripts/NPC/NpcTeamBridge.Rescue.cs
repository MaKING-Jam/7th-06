using MakingJam.Core;
using UnityEngine;

namespace MakingJam.NPC
{
    public sealed partial class NpcTeamBridge
    {
        void OnIncidentStarted(NpcIncident incident)
        {
            var slot = slots[(int)incident.Quest];
            slot.Phase = Phase.Incident;
            slot.Incident = incident;
            GameAudio.Play("s19_alarm_1", .3f);
            if (incident.Quest == NpcQuest.Balloon) incidentAudio.StartCrying();
            if (incident.Quest == NpcQuest.Cat) GameAudio.Play("sound_garage-cat-meow-8-fx-306184");
            if (incident.Quest == NpcQuest.Ladder) GameAudio.Play("dragon-studio-door-opening-397990");
            slot.Site = incident.Position;
            Show($"{DeviceNames[(int)incident.Quest]} 사고! Space로 구출");
            CutIn.Show(CutIn.Kind.Accident, incident.Quest);
        }

        bool StartRescue(NpcQuest quest)
        {
            var slot = slots[(int)quest];
            if (!Playing || slot.Phase != Phase.Incident || slot.Incident == null || slot.Incident.Resolved ||
                solving.HasValue || cleaning.HasValue || !player.CanAct) return false;
            if (SpaceTarget() != quest) return false;
            solving = quest;
            GameAudio.Play("s26_start_1");
            player.SetMinigame(true);
            director.Frozen = true;
            director.Rescuing = slot.Incident;
            return true;
        }

        // 미니게임 동안만 주민·정의로를 멈춘다. 박수 유도 2초 동안은 다시 움직이고(프로토타입 규칙),
        // 관객 수와 정의로 거리는 박수 유도가 끝나는 순간(Finish) 값으로 점수를 낸다.
        // 구출 중인 사건은 director.Rescuing이라 정의로가 먼저 구하지 않는다.
        void OnClapStarted(NpcQuest quest)
        {
            if (solving == quest) director.Frozen = false;
        }

        void OnArrival(NpcIncident incident)
        {
            if (solving == incident.Quest) return;
            Finish(incident.Quest, Outcome.Officer);
        }

        void OnIncidentExpired(NpcIncident incident)
        {
            var slot = slots[(int)incident.Quest];
            if (slot.Incident != incident) return;
            if (incident.Quest == NpcQuest.Balloon) incidentAudio.StopCrying();
            if (solving == incident.Quest) EndMinigame();
            LeaveEvidence(incident.Quest, false, 0);
            Notify("주민이 스스로 일어났어요");
        }

        // 판정 순간에 소리만 내고, 점수는 기존대로 박수 유도 종료 시 계산한다.
        void PlayRescueSound(NpcQuest quest, string grade)
        {
            if (grade != RescueResult.Perfect && grade != RescueResult.Good) return;
            var slot = slots[(int)quest];
            if (slot.Phase != Phase.Incident || slot.Incident == null || slot.Incident.Resolved) return;
            GameAudio.Cheer(slot.Incident.Audience, grade == RescueResult.Perfect);
        }

        // 먼저 끝난 결과만 관객을 가진다. 늦게 들어온 미니게임 콜백은 다시 점수를 내지 못한다.
        void Finish(NpcQuest quest, Outcome result)
        {
            var slot = slots[(int)quest];
            var incident = slot.Incident;
            if (slot.Phase != Phase.Incident || incident == null || incident.Resolved) return;
            if (quest == NpcQuest.Balloon) incidentAudio.StopCrying();
            int audience = incident.Audience;
            var cheering = result == Outcome.Player ? AudienceOf(incident) : null;
            // 정의로 근처 배수: 구출한 순간 정의로와 220px 안 ×2, 450px 안 ×1.5
            float near = director.NearOfficerMultiplier(player ? (Vector2)player.transform.position : incident.Position);
            // 반복 페널티는 구출하는 순간의 연속 구출 횟수로 정하고, 나대용이 구출했으면 횟수를 갱신한다.
            float factor = result == Outcome.Officer ? 0 : near * director.RepeatFactorOf(quest);
            if (result != Outcome.Officer) director.RecordRescue(quest);
            if (solving == quest) EndMinigame();
            director.ResolveIncident(incident, true, result == Outcome.Player);
            if (cheering != null) CheerAudience(cheering, incident, clap.LastClaps);
            LeaveEvidence(quest, true, result == Outcome.Officer ? NpcTuning.OfficerRescueWait : NpcTuning.PlayerRescueWait);
            Show(result == Outcome.Officer ? $"정의로 구출 성공 · 관객 {audience}명" :
                result == Outcome.Player ? $"구출! 관객 {audience}명 · 박수 ×{factor:0.##}" :
                $"아슬아슬 구출 · 관객 {audience}명");
            RescueEnded?.Invoke(quest, result, audience, factor);
            // 정의로가 다른 사고를 해결해도 진행 중인 선동 배수와 횟수는 보존한다.
            if (result != Outcome.Officer) slot.Points += clap.CalculateScore(audience, factor);
        }

        void EndMinigame()
        {
            if (bananaResult != null)
            {
                StopCoroutine(bananaResult);
                bananaResult = null;
                bananaGrade = null;
                clap.CancelClap();
            }
            solving = null;
            timing = false;
            player.SetMinigame(false);
            director.Frozen = false;
            director.Rescuing = null;
        }
    }
}
