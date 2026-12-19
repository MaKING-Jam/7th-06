using System;
using System.Collections.Generic;
using UnityEngine;

namespace MakingJam.NPC
{
    public sealed partial class NpcDirector
    {
        [Header("Crowd")]
        [SerializeField, Min(0)] float crowdRadius = 4;
        [SerializeField, Min(0)] float callDuration = 4;
        [SerializeField] NpcAgent[] afternoonExtras;

        public int AudienceCount { get; private set; }
        public event Action<int> AudienceChanged;
        public event Action<NpcAgent> TrapTriggered;
        public NpcAgent Victim { get; private set; }
        public bool TrapArmed { get; private set; }
        public float OfficerDistance(Vector2 point) => HasOfficer
            ? Vector2.Distance(point, officer.transform.position) : float.PositiveInfinity;

        readonly List<Vector2> seats = new List<Vector2>();
        NpcAgent[] regulars;
        NpcAgent[] shopGuests;
        int permanentCount;
        float guestsLeaveAt;
        float gatherAt;

        internal void CreateShopGuests(NpcAgent prefab)
        {
            shopGuests = new NpcAgent[4];
            for (int i = 0; i < shopGuests.Length; i++)
            {
                var guest = Instantiate(prefab, Door(i), Quaternion.identity);
                guest.gameObject.SetActive(false);
                shopGuests[i] = guest;
            }
        }

        static Vector2 Door(int i) => new Vector2(-4.5f + i * 3, 3.45f);

        void InviteGuests()
        {
            if (shopGuests == null || Mathf.Abs(destination.x) > 6) return;
            permanentCount = residents.Length;
            Array.Resize(ref residents, permanentCount + shopGuests.Length);
            for (int i = 0; i < shopGuests.Length; i++)
            {
                var guest = shopGuests[i];
                guest.transform.position = Door(i);
                guest.SetRoute(Door(i));
                guest.StopApplause();
                guest.gameObject.SetActive(true);
                residents[permanentCount + i] = guest;
                if (TryReserve(destination, guest.Walls, out var seat)) guest.Brain.Gather(seat, destination);
            }
        }

        void DismissGuests()
        {
            guestsLeaveAt = 0;
            if (permanentCount == 0) return;
            foreach (var guest in shopGuests) guest.gameObject.SetActive(false);
            Array.Resize(ref residents, permanentCount);
            permanentCount = 0;
        }

        float callTimer, triggerRadius;
        Vector2 trap;

        public void SetAfternoonExtras(params NpcAgent[] extras)
        {
            afternoonExtras = extras;
            if (started && UsesPlayerMap) ConfigureResidents(extras, 6);
        }

        // Keep regular residents on quest routes for all three rounds.
        public void SetAfternoon(bool enabled)
        {
            DismissGuests();
            if (regulars == null) regulars = residents ?? Array.Empty<NpcAgent>();
            var active = new List<NpcAgent>(regulars);
            if (afternoonExtras != null)
                foreach (var extra in afternoonExtras)
                {
                    if (!extra || extra.IsOfficer || active.Contains(extra)) continue;
                    if (!enabled && extra == Victim) EndIncident();
                    if (!enabled) { extra.Brain?.ResetObservation(); extra.StopApplause(); }
                    extra.gameObject.SetActive(enabled);
                    if (enabled) active.Add(extra);
                }
            residents = active.ToArray();
            UpdateCount();
        }

        public void ResetRound()
        {
            EndIncident();
            ResetQuestHistory();
            Array.Clear(inside, 0, inside.Length);
            SetInstalling(false);
            TrapArmed = false;
            SetAfternoon(false);
            if (officer) officer.Brain?.ResetObservation();
            foreach (var actor in residents)
                if (actor) { actor.Brain?.ResetObservation(); actor.StopApplause(); }
        }

        public void ArmTrap(Vector2 position, float radius = 0.4f)
        {
            if (!isActiveAndEnabled) return;
            trap = position;
            triggerRadius = Mathf.Max(0.01f, radius);
            TrapArmed = true;
        }

        public void DisarmTrap() => TrapArmed = false;

        static bool Active(NpcAgent actor) =>
            actor && actor.isActiveAndEnabled && !actor.IsOfficer && actor.Brain != null;

        public void UseMegaphone(Vector2 origin, float radius, float suspicion)
        {
            if (!isActiveAndEnabled) return;
            if (!IncidentActive)
            {
                ReleaseCrowd(false);
                callTimer = Mathf.Max(0.01f, callDuration);
            }
            Gather(origin, radius, IncidentActive ? destination : origin, suspicion);
        }

        void Gather(Vector2 origin, float radius, Vector2 center, float increase)
        {
            if (residents == null) return;
            var call = new Attempt();
            foreach (var actor in residents)
            {
                if (!Active(actor) || actor == Victim ||
                    Vector2.Distance(actor.transform.position, origin) > radius) continue;
                var brain = actor.Brain;
                if (increase > 0 && brain.RaiseSuspicion(increase))
                {
                    actor.Witnessed = call;
                    continue;
                }
                if (brain.IsWatching ||
                    brain.State == NpcState.Gathering || (!IncidentActive && brain.IsWitness)) continue;
                if (TryReserve(center, actor.Walls, out var seat)) brain.Gather(seat, center);
            }
        }

        bool TryReserve(Vector2 center, LayerMask walls, out Vector2 seat)
        {
            for (int ring = 1; ring <= 3; ring++)
            {
                int slots = 8 * ring;
                for (int i = 0; i < slots; i++)
                {
                    float arc = i * 2 * Mathf.PI / slots;
                    seat = center + new Vector2(Mathf.Cos(arc), Mathf.Sin(arc)) * (0.4f + 0.65f * ring);
                    if (UsesPlayerMap && (Mathf.Abs(seat.x) > 17.35f || Mathf.Abs(seat.y) > 3.7f)) continue;
                    if (seats.Contains(seat)) continue;
                    if (walls.value != 0 && (Physics2D.OverlapCircle(seat, 0.30f, walls) ||
                        Physics2D.Linecast(center, seat, walls))) continue;
                    seats.Add(seat);
                    return true;
                }
            }
            seat = default;
            return false;
        }

        void ReleaseCrowd(bool impressive)
        {
            callTimer = 0;
            seats.Clear();
            Victim = null;
            if (residents == null) return;
            foreach (var actor in residents)
                if (Active(actor)) actor.Brain.Release(impressive);
        }

        void UpdateCount()
        {
            int count = 0;
            if (IncidentActive && residents != null)
                foreach (var actor in residents)
                    if (Active(actor) && actor.Brain.IsWatching) count++;
            if (count == AudienceCount) return;
            AudienceCount = count;
            AudienceChanged?.Invoke(count);
        }

        void TickItems(float dt)
        {
            if (!IncidentActive && guestsLeaveAt > 0 && Time.time >= guestsLeaveAt) DismissGuests();
            if (IncidentActive && Time.time >= gatherAt)
            {
                gatherAt = Time.time + .5f;
                Gather(destination, crowdRadius, destination, 0);
            }
            if (callTimer > 0 && (callTimer -= dt) <= 0) ReleaseCrowd(false);
            if (residents == null) return;
            if (!TrapArmed || IncidentActive || !HasOfficer) return;
            NpcAgent nearest = null;
            float best = triggerRadius * triggerRadius;
            foreach (var actor in residents)
            {
                if (!Active(actor) || actor.Brain.IsWitness || actor.Brain.State == NpcState.Victim ||
                    (permanentCount != 0 && Array.IndexOf(shopGuests, actor) >= 0)) continue;
                float distance = ((Vector2)actor.transform.position - trap).sqrMagnitude;
                if (distance > best) continue;
                best = distance;
                nearest = actor;
            }
            if (!nearest || !BeginIncident(trap, nearest)) return;
            TrapArmed = false;
            TrapTriggered?.Invoke(nearest);
        }
    }
}
