using MakingJam.Core;
using UnityEngine;

namespace MakingJam.NPC
{
    public sealed partial class NpcTeamBridge
    {
        // 사고마다 증거가 하나 남는다. 정의로가 조사하러 오지 않는 증거는 30초 뒤 사라진다.
        void LeaveEvidence(NpcQuest quest, bool inspect, float delay)
        {
            var slot = slots[(int)quest];
            slot.Phase = Phase.Evidence;
            slot.Incident = null;
            slot.Site = director.EvidenceSpot(slot.Site);
            slot.Inspected = inspect;
            slot.EvidenceExpires = director.Now + NpcTuning.EvidenceLifetime;
            if (quest == NpcQuest.Banana) director.DisarmTrap();
            else
            {
                var trap = traps[(int)quest - 1];
                trap.GetComponent<TrapSolve>().Cancel();
                trap.currentState = TrapController.state.Solved;
                if (trap.Text_Space != null) trap.Text_Space.SetActive(false);
            }
            if (inspect) director.RequestInspection(quest, slot.Site, delay);
        }

        void ClearEvidence(NpcQuest quest)
        {
            var slot = slots[(int)quest];
            if (slot.Phase != Phase.Evidence) return;
            director.CancelInspection(quest);
            if (cleaning == quest) StopCleanup();
            slot.Phase = Phase.Idle;
            slot.Inspected = false;
            // 증거가 정리되면 그 사고의 박수는 확정된다.
            slot.Points = 0;
            slot.ReadyAt = director.Now + NpcTuning.DeviceCooldown;
            if (quest != NpcQuest.Banana) ResetTrap(traps[(int)quest - 1]);
        }

        void OnEvidenceFound(NpcQuest quest)
        {
            if (!Playing || slots[(int)quest].Phase != Phase.Evidence) return;
            GameAudio.Play("s44_clue_1", .28f);
            director.RegisterStrike(director.Officer, quest, "정의로가 증거를 찾았습니다!");
        }

        void StopCleanup()
        {
            cleaning = null;
            director.EndCleanup();
        }

        NpcQuest? EvidenceInReach()
        {
            Vector2 p = player.transform.position;
            NpcQuest? best = null;
            float distance = NpcTuning.CleanupRange;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].Phase != Phase.Evidence) continue;
                float d = Vector2.Distance(p, slots[i].Site);
                if (d > distance) continue;
                distance = d;
                best = (NpcQuest)i;
            }
            return best;
        }

        // Space 꾹 0.8초. 중간에 놓으면 게이지가 줄어든다.
        void UpdateCleanup()
        {
            var target = EvidenceInReach();
            bool held = Input.GetKey(KeyCode.Space) && !waitForSpaceRelease && player.CanMove && target.HasValue;
            if (cleaning.HasValue && (!held || target != cleaning)) StopCleanup();
            if (held && !cleaning.HasValue && !director.Installing && director.BeginCleanup(target.Value))
            {
                cleaning = target;
                if (target == NpcQuest.Banana) GameAudio.Play("freesound_community-086374_shaken-bush-40116", .35f);
            }
            if (cleaning.HasValue)
            {
                cleanupProgress += Time.deltaTime / NpcTuning.CleanupSeconds;
                if (cleanupProgress >= 1)
                {
                    var quest = cleaning.Value;
                    cleanupProgress = 0;
                    ClearEvidence(quest);
                    Notify("증거 제거 · 20초 후 재사용");
                }
            }
            else cleanupProgress = Mathf.Max(0, cleanupProgress - Time.deltaTime / NpcTuning.CleanupSeconds);
        }

        void ExpireEvidence()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot.Phase == Phase.Evidence && !slot.Inspected && director.Now >= slot.EvidenceExpires)
                    ClearEvidence((NpcQuest)i);
            }
        }
    }
}
