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

        // 사고 지점을 보고 있던 주민(관객 수에 들어간 주민) 머리 위에 박수 연출을 띄운다.
        void CheerAudience(NpcIncident incident, int claps)
        {
            var audience = new List<Transform>();
            foreach (var actor in director.Residents)
                if (IsAudienceOf(actor, incident)) audience.Add(actor.transform);
            ClapCheer.Play(audience, claps);
        }

        static bool IsAudienceOf(NpcAgent actor, NpcIncident incident) =>
            actor && actor.isActiveAndEnabled && actor.Brain != null && actor.Brain.IsWatching &&
            actor.Brain.Focus == incident.Position &&
            Vector2.Distance(actor.Brain.Position, incident.Position) <= NpcTuning.AudienceRadius + .01f;
    }
}
