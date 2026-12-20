using System;
using System.Collections.Generic;
using UnityEngine;

namespace MakingJam.NPC
{
    public sealed partial class NpcDirector
    {
        [Header("Crowd")]
        [SerializeField, Min(0)] float callDuration = 4;
        [SerializeField] NpcAgent[] afternoonExtras;

        public int AudienceCount { get; private set; }
        public event Action<int> AudienceChanged;
        public event Action<NpcAgent> TrapTriggered;
        public event Action<int, int> ComboScored;
        public float OfficerDistance(Vector2 point) => HasOfficer
            ? Vector2.Distance(point, officer.transform.position) : float.PositiveInfinity;

        NpcAgent[] regulars;
        readonly List<NpcAgent> shopGuests = new List<NpcAgent>();
        readonly List<NpcAgent> departing = new List<NpcAgent>();
        NpcAgent guestPrefab;
        Action<NpcAgent, int> configureGuest;
        int permanentCount;
        float guestsLeaveAt;
        NpcIncident guestIncident;

        internal void CreateShopGuests(NpcAgent prefab, Action<NpcAgent, int> configure = null)
        {
            guestPrefab = prefab;
            configureGuest = configure;
            for (int i = 0; i < 6; i++) AddGuest(i);
        }

        NpcAgent AddGuest(int i)
        {
            var guest = Instantiate(guestPrefab, Door(1, i), Quaternion.identity);
            guest.name = "Shop guest " + (shopGuests.Count + 1);
            guest.Configure(i, false);
            configureGuest?.Invoke(guest, i);
            guest.gameObject.SetActive(false);
            shopGuests.Add(guest);
            return guest;
        }

        // 0 공원, 1 상가 거리, 2 공사장·학교 앞
        public static int Zone(float x) => x < -5.6f ? 0 : x < 6.2f ? 1 : 2;
        static readonly int[] GuestCount = { 3, 6, 4 };

        // 구경꾼은 맵 위쪽(가게 문, 공원 산책로, 학교 앞)에서 걸어 나온다.
        static Vector2 Door(int zone, int i)
        {
            switch (zone)
            {
                case 0: return new Vector2(-13.5f + i * 2.6f, 3.45f);
                case 1: return new Vector2(new[] { -2.2f, .5f, 3.9f, -3.4f, 1.8f, 5.1f }[i % 6], 3.5f);
                default: return new Vector2(i % 2 == 0 ? 10.4f - i * .3f : 17f, 3.4f);
            }
        }

        void InviteGuests(NpcIncident incident)
        {
            if (!guestPrefab || permanentCount != 0) return;
            int zone = Zone(incident.Position.x);
            int count = GuestCount[zone];
            guestIncident = incident;
            guestsLeaveAt = 0;
            permanentCount = residents.Length;
            Array.Resize(ref residents, permanentCount + count);
            for (int i = 0; i < count; i++)
            {
                // 돌아가는 중인 주민은 재배치하지 않는다.
                var guest = shopGuests.Find(actor => !actor.gameObject.activeSelf) ?? AddGuest(i);
                Vector2 door = Door(zone, i);
                guest.transform.position = door;
                guest.SetRoute(door);
                guest.Brain.EnterFrom(door, i * .09f);
                guest.StopApplause();
                guest.gameObject.SetActive(true);
                residents[permanentCount + i] = guest;
                if (TryReserve(incident, out var seat)) guest.Brain.Gather(seat, incident.Position);
            }
        }

        void DismissGuests(bool walkOut = false)
        {
            guestsLeaveAt = 0;
            guestIncident = null;
            if (!walkOut)
            {
                foreach (var guest in departing) guest.gameObject.SetActive(false);
                departing.Clear();
            }
            if (permanentCount == 0) return;
            for (int i = permanentCount; i < residents.Length; i++)
            {
                var guest = residents[i];
                listeners.Remove(guest);
                if (walkOut && !guest.Brain.WaitingToEnter)
                {
                    guest.StopApplause();
                    guest.Brain.LeaveThroughDoor();
                    departing.Add(guest);
                }
                else guest.gameObject.SetActive(false);
            }
            Array.Resize(ref residents, permanentCount);
            permanentCount = 0;
        }

        // 관객 집계와 사고 판정에서 빠진 뒤에도 출입구에 도착할 때까지 걷는다.
        void StepDepartures(float dt)
        {
            for (int i = departing.Count - 1; i >= 0; i--)
            {
                var guest = departing[i];
                guest.Step(dt, null, 0, Vector2.zero, canSee: false);
                if (guest.Brain.ExitAlpha > 0) continue;
                guest.gameObject.SetActive(false);
                departing.RemoveAt(i);
            }
        }

        bool IsGuest(NpcAgent actor) => permanentCount != 0 && shopGuests.Contains(actor);

        public void SetAfternoonExtras(params NpcAgent[] extras)
        {
            afternoonExtras = extras;
            if (started) ConfigureResidents(extras, 16);
        }

        // 낮에는 10명이 맵 위쪽에서 새로 들어오고 밤에는 다시 빠진다.
        public void SetAfternoon(bool enabled)
        {
            leavingExtras.Clear();
            DismissGuests();
            if (regulars == null) regulars = residents ?? Array.Empty<NpcAgent>();
            var active = new List<NpcAgent>(regulars);
            if (afternoonExtras != null)
                for (int i = 0; i < afternoonExtras.Length; i++)
                {
                    var extra = afternoonExtras[i];
                    if (!extra || extra.IsOfficer || active.Contains(extra)) continue;
                    if (!enabled)
                    {
                        foreach (var item in incidents)
                            if (item.Victim == extra && !item.Resolved) ResolveIncident(item, false);
                        extra.Brain?.ResetObservation();
                        extra.StopApplause();
                    }
                    else if (!extra.gameObject.activeSelf)
                    {
                        extra.Brain.EnterFrom(Door(i % 3, i / 3), i * .13f);
                        extra.transform.position = extra.Brain.Position;
                    }
                    extra.gameObject.SetActive(enabled);
                    if (enabled) active.Add(extra);
                }
            residents = active.ToArray();
            UpdateCount();
        }

        public void ResetRound(bool keepSuspicion = false)
        {
            StopHorn();
            ClearIncidents();
            ResetQuestHistory();
            SetInstalling(false);
            ClearBanana();
            Frozen = false;
            Rescuing = null;
            SetAfternoon(false);
            if (officer) officer.Brain?.ResetObservation(keepSuspicion);
            foreach (var actor in residents)
            {
                if (!actor) continue;
                actor.Brain?.ResetObservation(keepSuspicion);
                actor.StopApplause();
                if (actor.Brain == null || !actor.Brain.IsWitness) actor.Witnessed = null;
            }
        }

        static bool Active(NpcAgent actor) =>
            actor && actor.isActiveAndEnabled && !actor.IsOfficer && actor.Brain != null && !actor.Brain.WaitingToEnter;

        static bool Watching(NpcAgent actor, NpcIncident incident) =>
            actor && actor.isActiveAndEnabled && actor.Brain != null && (actor.Brain.State == NpcState.Audience || actor.Brain.State == NpcState.Gathering) &&
            actor.Brain.Focus == incident.Position;

        const float HornSeconds = 6;
        // 확성기로 부른 주민별 초당 의심 상승량 (주민마다 무작위)
        readonly Dictionary<NpcAgent, float> listeners = new Dictionary<NpcAgent, float>();
        float hornUntil, hornMin, hornMax;

        // 들키면 확성기로 부른 주민의 의심 상승도 거기서 끝난다.
        void StopHorn()
        {
            hornUntil = 0;
            listeners.Clear();
        }
        Attempt hornAttempt;

        // 호출 범위는 플레이어 기준, 목적지는 가장 가까운 진행 중 사고다.
        // 주민마다 의심이 minSuspicion~maxSuspicion 사이로 무작위로 오르되 MegaphoneSuspicionCap에서 멈춘다.
        // 정의로는 끌려오지 않고 의심만 오른다.
        public void UseMegaphone(Vector2 origin, float radius, float minSuspicion, float maxSuspicion, float officerSuspicion = 0)
        {
            if (!isActiveAndEnabled) return;
            foreach (var item in incidents)
                if (item.Call) { item.CallUntil = Now; }
            TickIncidents();
            var target = NearestOpen(origin, float.PositiveInfinity);
            if (target == null)
            {
                target = new NpcIncident { Call = true, Position = NpcTuning.ClampWalkable(origin), StartedAt = Now };
                target.CallUntil = Now + Mathf.Max(.01f, callDuration);
                incidents.Add(target);
            }
            listeners.Clear();
            hornAttempt = new Attempt();
            hornUntil = Now + HornSeconds;
            hornMin = minSuspicion;
            hornMax = Mathf.Max(minSuspicion, maxSuspicion);
            Gather(origin, radius, target, hornMax > 0);
            if (officerSuspicion > 0 && HasOfficer &&
                Vector2.Distance(officer.transform.position, origin) <= radius &&
                officer.Brain.RaiseSuspicion(officerSuspicion))
                Notify(officer, hornAttempt);
        }

        // 사고 주변을 걷는 주민을 가장 가까운 사고 현장으로 모은다.
        // listen: 확성기 호출이면 모인 주민의 의심도 오르게 한다.
        void Gather(Vector2 origin, float radius, NpcIncident forced = null, bool listen = false)
        {
            if (residents == null) return;
            foreach (var actor in residents)
            {
                if (!Active(actor) || IsVictim(actor) ||
                    Vector2.Distance(actor.transform.position, origin) > radius) continue;
                var brain = actor.Brain;
                if (brain.Incapacitated || (forced != null && brain.State != NpcState.Patrol)) continue;
                if (brain.IsWatching || brain.State == NpcState.Gathering) continue;
                var incident = forced ?? NearestOpen(actor.transform.position, NpcTuning.CrowdRadius);
                // 신고하러 가던 목격자도 사고 현장은 구경한다. 멋진 구출을 보면 의심을 잊는다.
                if (incident == null || (incident.Call && brain.IsWitness)) continue;
                if (TryReserve(incident, out var seat))
                {
                    brain.Gather(seat, incident.Position);
                    if (forced != null && listen) listeners[actor] = UnityEngine.Random.Range(hornMin, hornMax) / HornSeconds;
                }
            }
        }

        NpcIncident NearestOpen(Vector2 from, float distance)
        {
            NpcIncident best = null;
            foreach (var item in incidents)
            {
                if (item.Resolved || item.Call) continue;
                float d = Vector2.Distance(from, item.Position);
                if (d > distance) continue;
                distance = d;
                best = item;
            }
            return best;
        }

        bool IsVictim(NpcAgent actor)
        {
            foreach (var item in incidents) if (item.Victim == actor && !item.Resolved) return true;
            return false;
        }

        // 한 줄에 7명씩, 바깥으로 줄을 늘린다. 셋째 줄까지가 박수로 세는 150px 안이다.
        bool TryReserve(NpcIncident incident, out Vector2 seat)
        {
            Vector2 center = incident.Position;
            for (int ring = 1; ring <= 4; ring++)
            {
                int slots = 7 * ring;
                float radius = .75f + .6f * (ring - 1);
                for (int i = 0; i < slots; i++)
                {
                    float arc = (i + .5f * (ring % 2)) * 2 * Mathf.PI / slots;
                    seat = center + new Vector2(Mathf.Cos(arc), Mathf.Sin(arc) * .8f) * radius;
                    if (!NpcTuning.Walkable.Contains(seat)) continue;
                    if (incident.Seats.Contains(seat)) continue;
                    incident.Seats.Add(seat);
                    return true;
                }
            }
            seat = default;
            return false;
        }

        void ReleaseIncident(NpcIncident incident)
        {
            incident.Seats.Clear();
            if (guestIncident == incident && permanentCount != 0) guestsLeaveAt = Now + 1.5f;
            if (residents == null) return;
            foreach (var actor in residents)
                if (Watching(actor, incident)) actor.Brain.Release(incident.Impressive);
        }

        void UpdateCount()
        {
            int total = 0;
            foreach (var item in incidents)
            {
                if (item.Call) continue;
                int count = 0;
                if (residents != null)
                    foreach (var actor in residents)
                        if (Active(actor) && actor.Brain.IsWatching && actor.Brain.Focus == item.Position &&
                            Vector2.Distance(actor.Brain.Position, item.Position) <= NpcTuning.AudienceRadius + .01f)
                            count++;
                item.Audience = count;
                if (!item.Resolved) total += count;
            }
            if (total == AudienceCount) return;
            AudienceCount = total;
            AudienceChanged?.Invoke(total);
        }

        // ---- 바나나 ----
        public bool TrapArmed { get; private set; }
        public Vector2 TrapPosition { get; private set; }
        public NpcAgent SlipVictim { get; private set; }
        public int Combo { get; private set; }

        public void ArmTrap(Vector2 position)
        {
            if (!isActiveAndEnabled) return;
            TrapPosition = position;
            TrapArmed = true;
        }

        public void DisarmTrap() => TrapArmed = false;

        void ClearBanana()
        {
            TrapArmed = false;
            SlipVictim = null;
            Combo = 0;
        }

        void TickBanana(float dt)
        {
            if (residents == null) return;
            if (TrapArmed && HasOfficer && IncidentFor(NpcQuest.Banana) == null && !SlipVictim)
            {
                NpcAgent nearest = null;
                float best = NpcTuning.TrapTrigger * NpcTuning.TrapTrigger;
                foreach (var actor in residents)
                {
                    if (!Active(actor) || actor.Brain.IsWitness || actor.Brain.Incapacitated || IsGuest(actor)) continue;
                    float distance = ((Vector2)actor.transform.position - TrapPosition).sqrMagnitude;
                    if (distance > best) continue;
                    best = distance;
                    nearest = actor;
                }
                if (nearest)
                {
                    // 걷던 방향 그대로 200px 미끄러진다.
                    TrapArmed = false;
                    SlipVictim = nearest;
                    Combo = 0;
                    Vector2 dir = nearest.Brain.Velocity.sqrMagnitude > .0001f
                        ? nearest.Brain.Velocity.normalized : nearest.Brain.Facing;
                    nearest.Brain.Slide(dir, NpcTuning.SlipDistance, true);
                    TrapTriggered?.Invoke(nearest);
                }
            }
            CheckBumps();
        }

        // 미끄러지는 주민 50px 안의 주민과 부딪힌다. 부딪힌 쪽은 그 자리에서 멈추고(피해자면 거기가 사고 지점),
        // 부딪힌 주민이 같은 방향으로 50px씩 줄어든 거리를 이어서 미끄러진 뒤 5초 기절한다.
        // 같은 프레임에 여러 명이면 전부 부딪힌다. 이미 미끄러지거나 기절한 주민, 피해자는 다시 부딪히지 않는다.
        void CheckBumps()
        {
            foreach (var mover in residents)
            {
                if (!Active(mover) || mover.Brain.State != NpcState.Sliding || mover.Brain.SlideEnding) continue;
                Vector2 dir = mover.Brain.SlideDirection;
                bool hit = false;
                foreach (var other in residents)
                {
                    if (other == mover || !Active(other) || other.Brain.Incapacitated || IsVictim(other)) continue;
                    if (Vector2.Distance(other.transform.position, mover.transform.position) > NpcTuning.BumpRadius) continue;
                    Combo++;
                    other.Brain.Slide(dir, NpcTuning.BumpDistance(Combo), false);
                    ComboScored?.Invoke(Combo, NpcTuning.ComboPoints * Combo);
                    hit = true;
                }
                if (hit) mover.Brain.StopSlide();
            }
        }

        void OnSlipStopped(NpcAgent actor)
        {
            if (actor != SlipVictim) return;
            SlipVictim = null;
            var incident = BeginIncident(NpcQuest.Banana, actor.transform.position, actor);
            if (incident == null) actor.Brain.ResumePatrol();
        }
    }
}
