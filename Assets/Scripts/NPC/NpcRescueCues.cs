using System.Collections.Generic;
using UnityEngine;

namespace MakingJam.NPC
{
    // 구출 흐름의 연출 신호: 목격자 컷인, 구출 직후 관객 머리 위 박수.
    public sealed partial class NpcTeamBridge
    {
        void OnWitness(NpcAgent witness)
        {
            if (Playing) CutIn.Show(CutIn.Kind.Witness);
        }

        // 사고 지점을 보고 있던 주민(관객 수에 들어간 주민). 사건이 정리되기 전에 모아 둔다.
        List<NpcAgent> AudienceOf(NpcIncident incident)
        {
            var audience = new List<NpcAgent>();
            foreach (var actor in director.Residents)
                if (IsAudienceOf(actor, incident)) audience.Add(actor);
            return audience;
        }

        // 관객이 박수 치는 모습과 머리 위 박수 아이콘, 사고 지점에서 터지는 박수를 같은 시간 동안 보여 준다.
        static void CheerAudience(List<NpcAgent> audience, NpcIncident incident, int claps)
        {
            float seconds = ClapCheer.Duration(claps);
            var targets = new List<Transform>(audience.Count);
            foreach (var actor in audience)
            {
                actor.Applaud(seconds);
                targets.Add(actor.transform);
            }
            ClapCheer.Play(targets, claps, incident.Position);
        }

        static bool IsAudienceOf(NpcAgent actor, NpcIncident incident) =>
            actor && actor.isActiveAndEnabled && actor.Brain != null && actor.Brain.IsWatching &&
            actor.Brain.Focus == incident.Position &&
            Vector2.Distance(actor.Brain.Position, incident.Position) <= NpcTuning.AudienceRadius + .01f;
    }
}
