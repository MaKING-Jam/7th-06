using System;
using System.Collections.Generic;

namespace MakingJam.NPC
{
    // 챌린지 모드의 시간대 변경. 일반 모드의 SetAfternoon과 달리 사고·의심·증거·구경꾼을 그대로 두고
    // 낮 주민 10명만 출입구로 걸어 들어오거나 걸어 나간다.
    public sealed partial class NpcDirector
    {
        // 밤이 됐지만 사고·신고·구경에 참여 중이라 볼일이 끝난 뒤 나갈 낮 주민
        readonly List<NpcAgent> leavingExtras = new List<NpcAgent>();

        public void ShiftAfternoon(bool enabled)
        {
            if (regulars == null) regulars = residents ?? Array.Empty<NpcAgent>();
            if (afternoonExtras == null) return;
            if (enabled)
            {
                leavingExtras.Clear();
                for (int i = 0; i < afternoonExtras.Length; i++)
                {
                    var extra = afternoonExtras[i];
                    if (!extra || extra.IsOfficer || Array.IndexOf(residents, extra) >= 0) continue;
                    departing.Remove(extra);
                    extra.Brain.EnterFrom(Door(i % 3, i / 3), i * .13f);
                    extra.transform.position = extra.Brain.Position;
                    extra.StopApplause();
                    extra.Witnessed = null;
                    extra.gameObject.SetActive(true);
                    AddPermanent(extra);
                }
            }
            else
            {
                foreach (var extra in afternoonExtras)
                    if (extra && Array.IndexOf(residents, extra) >= 0 && !leavingExtras.Contains(extra))
                        leavingExtras.Add(extra);
                ReleaseLeavingExtras();
            }
            UpdateCount();
        }

        // 볼일이 끝난 낮 주민부터 관객·사고 판정에서 빼고 출입구로 보낸다. StepSimulation마다 확인한다.
        void ReleaseLeavingExtras()
        {
            for (int i = leavingExtras.Count - 1; i >= 0; i--)
            {
                var extra = leavingExtras[i];
                if (extra && Busy(extra)) continue;
                leavingExtras.RemoveAt(i);
                if (!extra) continue;
                RemovePermanent(extra);
                listeners.Remove(extra);
                extra.StopApplause();
                extra.Witnessed = null;
                if (!extra.gameObject.activeSelf) continue;
                extra.Brain.LeaveThroughDoor();
                departing.Add(extra);
            }
        }

        // 사고 피해자, 미끄러지는 중, 신고하러 가는 중, 사고 현장 구경 중이면 아직 나가지 않는다.
        bool Busy(NpcAgent actor)
        {
            var brain = actor.Brain;
            if (brain == null || !actor.gameObject.activeSelf) return false;
            if (brain.Incapacitated || brain.IsWitness || actor == SlipVictim) return true;
            if (brain.State == NpcState.Audience || brain.State == NpcState.Gathering) return true;
            foreach (var item in incidents)
                if (!item.Resolved && item.Victim == actor) return true;
            return false;
        }

        // 구경꾼이 붙어 있으면 상주 주민 목록(permanentCount 앞쪽)에 넣고 뺀다.
        void AddPermanent(NpcAgent actor)
        {
            int at = permanentCount != 0 ? permanentCount : residents.Length;
            var list = new List<NpcAgent>(residents);
            list.Insert(at, actor);
            residents = list.ToArray();
            if (permanentCount != 0) permanentCount++;
        }

        void RemovePermanent(NpcAgent actor)
        {
            int index = Array.IndexOf(residents, actor);
            if (index < 0) return;
            var list = new List<NpcAgent>(residents);
            list.RemoveAt(index);
            residents = list.ToArray();
            if (permanentCount != 0 && index < permanentCount) permanentCount--;
        }
    }
}
