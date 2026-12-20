using System;
using System.Collections.Generic;
using UnityEngine;

namespace MakingJam.NPC
{
    // 사고 한 건. 장치마다 동시에 하나씩, 최대 네 건이 함께 진행될 수 있다.
    public sealed class NpcIncident
    {
        public NpcQuest Quest { get; internal set; }
        public Vector2 Position { get; internal set; }
        public NpcAgent Victim { get; internal set; }
        public float StartedAt { get; internal set; }
        public int Audience { get; internal set; }
        public bool Resolved { get; internal set; }
        public bool Call { get; internal set; }
        public Vector2 OfficerSpot => NpcTuning.ClampWalkable(Position + NpcTuning.OfficerSpotOffset);
        internal readonly List<Vector2> Seats = new List<Vector2>();
        internal float LingerUntil, CallUntil;
        internal bool Impressive;
    }

    // Attach one director to the scene. The game owns strike count and quest resolution.
    public sealed partial class NpcDirector : MonoBehaviour
    {
        [SerializeField] Transform player;
        [SerializeField] NpcAgent officer;
        [SerializeField] NpcAgent[] residents;

        public event Action<NpcAgent, NpcQuest?> Detected;
        public event Action<bool> InstallationChanged;
        public event Action<NpcIncident> OfficerArrived;
        public event Action<NpcIncident> IncidentStarted;
        // 주민이 의심 100에 닿아 신고하러 가기 시작할 때
        public event Action<NpcAgent> WitnessStarted;
        public event Action<NpcIncident> IncidentExpired;
        public event Action<NpcQuest> EvidenceFound;
        public event Action ResidentStunned;
        public int ObserverCount { get; private set; }
        public bool OfficerObserving { get; private set; }
        public bool CleaningEvidence => Installing && attempt.Cleanup;
        public bool Installing { get; private set; }
        public NpcQuest? ActionQuest { get; private set; }
        public NpcAgent Officer => officer;
        public IReadOnlyList<NpcAgent> Residents => residents ?? Array.Empty<NpcAgent>();
        public Transform Player { get => player; set => player = value; }

        // 미니게임 동안 주민과 정의로는 전부 멈춘다. 사고 시간도 흐르지 않는다.
        public bool Frozen { get; set; }
        // 나대용이 구출 중(미니게임·박수 유도)인 사건. 정의로가 가로채지 않고, 시간이 지나도 저절로 끝나지 않는다.
        public NpcIncident Rescuing { get; set; }
        public float Now { get; private set; }

        bool HasOfficer => officer && officer.IsOfficer && officer.isActiveAndEnabled;
        float actionGain;
        NpcIncident officerTarget;
        // Witnesses can reach the officer after a new installation has begun.
        internal sealed class Attempt { public bool Reported, Cleanup; public NpcQuest? Quest; }
        Attempt attempt = new Attempt();

        readonly List<NpcIncident> incidents = new List<NpcIncident>();
        public IReadOnlyList<NpcIncident> Incidents => incidents;
        public bool IncidentActive
        {
            get
            {
                foreach (var item in incidents) if (!item.Resolved && !item.Call) return true;
                return false;
            }
        }

        public NpcIncident IncidentFor(NpcQuest quest)
        {
            foreach (var item in incidents)
                if (!item.Resolved && !item.Call && item.Quest == quest) return item;
            return null;
        }

        public void Bind(Transform target, NpcAgent police, params NpcAgent[] citizens)
        {
            ClearIncidents();
            SetInstalling(false);
            player = target;
            officer = police;
            regulars = residents = citizens;
            ResetQuestHistory();
            ClearBanana();
            if (officer && officer.IsOfficer) officer.Brain?.ResetObservation();
            if (residents == null) return;
            if (started) ConfigurePatrols();
            foreach (var resident in residents)
            {
                if (!resident) continue;
                resident.Witnessed = null;
                resident.Brain?.ResetObservation();
            }
        }

        // gainPerSecond: 주민 시야 기준 초당 의심. 정의로는 NpcAgent에서 3배가 된다.
        public void SetInstalling(bool active, float residentMultiplier = 1) =>
            SetAction(active, ActionQuest, NpcTuning.SetupGain, residentMultiplier);

        internal float residentMultiplier = 1;

        public void SetAction(bool active, NpcQuest? quest, float gainPerSecond, float repeatMultiplier = 1)
        {
            if (active && !isActiveAndEnabled) return;
            bool changed = Installing != active;
            if (active && changed)
            {
                attempt = new Attempt { Quest = quest };
                if (HasOfficer) officer.Brain?.BeginAction();
                if (residents != null)
                    foreach (var resident in residents)
                        if (resident) resident.Brain?.BeginAction();
            }
            if (!active)
            {
                pendingQuest = null;
                ObserverCount = 0;
                OfficerObserving = false;
            }
            Installing = active;
            ActionQuest = active ? quest : null;
            actionGain = active ? gainPerSecond : 0;
            residentMultiplier = Mathf.Max(0, repeatMultiplier);
            if (changed) InstallationChanged?.Invoke(active);
        }

        public float SetupSuspicionMultiplier => residentMultiplier;

        // 사고 시작. 같은 장치의 사고가 진행 중이면 거절한다.
        public NpcIncident BeginIncident(NpcQuest quest, Vector2 position, NpcAgent victim)
        {
            if (!isActiveAndEnabled || IncidentFor(quest) != null) return null;
            if (victim && (!Active(victim) || residents == null || Array.IndexOf(residents, victim) < 0)) return null;
            var incident = new NpcIncident
            {
                Quest = quest,
                Position = NpcTuning.ClampWalkable(position),
                Victim = victim,
                StartedAt = Now
            };
            if (victim && victim.Brain.State != NpcState.Victim) victim.Brain.Fall();
            incidents.Add(incident);
            InviteGuests(incident);
            Gather(incident.Position, NpcTuning.CrowdRadius);
            IncidentStarted?.Invoke(incident);
            return incident;
        }

        // 구출이 끝나면 관객은 2초 동안 박수를 치고 흩어진다.
        public void ResolveIncident(NpcIncident incident, bool rescued, bool impressive = false)
        {
            if (incident == null || incident.Resolved) return;
            incident.Resolved = true;
            incident.Impressive = rescued && impressive;
            incident.LingerUntil = Now + (rescued ? 2 : 0);
            if (rescued && residents != null)
                foreach (var actor in residents)
                    if (Watching(actor, incident) && actor.Brain.IsWatching) actor.Applaud(2);
            if (incident.Victim && incident.Victim.Brain != null &&
                incident.Victim.Brain.State == NpcState.Victim) incident.Victim.Brain.ResumePatrol();
            if (officerTarget == incident)
            {
                officerTarget = null;
                if (HasOfficer && officer.Brain.State == NpcState.Responding) officer.Brain.ResumePatrol();
            }
            if (incident.LingerUntil <= Now) ReleaseIncident(incident);
            UpdateCount();
        }

        void ClearIncidents()
        {
            listeners.Clear();
            for (int i = incidents.Count - 1; i >= 0; i--)
            {
                var item = incidents[i];
                if (!item.Resolved) ResolveIncident(item, false);
                ReleaseIncident(item);
            }
            incidents.Clear();
            inspections.Clear();
            officerTarget = null;
            inspecting = null;
            DismissGuests();
        }

        void LateUpdate()
        {
            if (!MakingJam.Player.PlayerSandbox.Paused) StepSimulation(Time.deltaTime);
        }

        public void StepSimulation(float dt)
        {
            if (dt <= 0 || Frozen) return;
            Now += dt;
            StepDepartures(dt);
            if (leavingExtras.Count > 0) ReleaseLeavingExtras();
            TickIncidents();
            TickBanana(dt);
            if (HasOfficer) StepOfficer(dt);
            StepResidents(dt);
            UpdateObservers();
            CheckVisits();
            SeparateResidents(dt);
            UpdateCount();
        }

        void UpdateObservers()
        {
            bool wasObserved = OfficerObserving;
            ObserverCount = 0;
            OfficerObserving = false;
            if (!Installing || attempt.Reported) return;
            OfficerObserving = HasOfficer && officer.Brain.SeesPlayer && GainFor(officer) > 0;
            if (OfficerObserving)
            {
                ObserverCount++;
                if (!wasObserved) AlertRaised?.Invoke("정의로: 어? 거기 뭐 해요?");
            }
            if (residents == null) return;
            foreach (var actor in residents)
                if (Active(actor) && actor.Brain.SeesPlayer && !actor.Brain.IsWitness &&
                    !actor.Brain.Incapacitated && GainFor(actor) > 0) ObserverCount++;
        }

        float GainFor(NpcAgent actor) =>
            actor.IsOfficer ? actionGain : actionGain * residentMultiplier;

        void TickIncidents()
        {
            for (int i = incidents.Count - 1; i >= 0; i--)
            {
                var item = incidents[i];
                if (item.Call)
                {
                    if (Now >= item.CallUntil) { ReleaseIncident(item); incidents.RemoveAt(i); }
                    continue;
                }
                if (item.Resolved)
                {
                    if (Now >= item.LingerUntil) { ReleaseIncident(item); incidents.RemoveAt(i); }
                    continue;
                }
                if (item != Rescuing && Now - item.StartedAt >= NpcTuning.IncidentTimeout)
                {
                    ResolveIncident(item, false);
                    IncidentExpired?.Invoke(item);
                    continue;
                }
                if (Now >= item.CallUntil)
                {
                    item.CallUntil = Now + .5f;
                    Gather(item.Position, NpcTuning.CrowdRadius);
                }
            }
            if (guestsLeaveAt > 0 && Now >= guestsLeaveAt) DismissGuests(walkOut: true);
        }

        // ---- 정의로 ----
        readonly List<(NpcQuest quest, Vector2 point, float delay)> inspections =
            new List<(NpcQuest, Vector2, float)>();
        NpcQuest? inspecting;
        public NpcQuest? Inspecting => inspecting;
        public NpcIncident OfficerTarget => officerTarget;

        // 구출이 끝난 사고의 증거를 조사하러 간다. 플레이어가 먼저 치우면 CancelInspection.
        public void RequestInspection(NpcQuest quest, Vector2 evidence, float delay)
        {
            CancelInspection(quest);
            inspections.Add((quest, evidence, delay));
            if (!HasOfficer) return;
            var state = officer.Brain.State;
            if (state != NpcState.Investigating && state != NpcState.Responding) StartNextInspection();
        }

        public void CancelInspection(NpcQuest quest)
        {
            inspections.RemoveAll(item => item.quest == quest);
            if (inspecting != quest) return;
            inspecting = null;
            if (HasOfficer && officer.Brain.State == NpcState.Investigating) officer.Brain.ResumePatrol();
        }

        bool StartNextInspection()
        {
            if (inspections.Count == 0) return false;
            var job = inspections[0];
            inspections.RemoveAt(0);
            inspecting = job.quest;
            officer.Brain.Inspect(job.point, job.delay);
            return true;
        }

        NpcIncident NearestIncident(Vector2 from, out float distance)
        {
            NpcIncident best = null;
            distance = float.PositiveInfinity;
            foreach (var item in incidents)
            {
                if (item.Resolved || item.Call || item == Rescuing || Now - item.StartedAt < NpcTuning.DispatchDelay) continue;
                float d = Vector2.Distance(from, item.OfficerSpot);
                if (d >= distance) continue;
                distance = d;
                best = item;
            }
            return best;
        }

        void StepOfficer(float dt)
        {
            var brain = officer.Brain;
            Vector2 at = officer.transform.position;
            if (brain.State == NpcState.Responding)
            {
                // 가는 도중 다른 사고가 15% 이상 더 가까워지면 그쪽으로 바꾼다.
                var nearest = NearestIncident(at, out float d);
                if (officerTarget == null || officerTarget.Resolved || officerTarget == Rescuing) officerTarget = nearest;
                else if (nearest != null && nearest != officerTarget &&
                         d < NpcTuning.RetargetRatio * Vector2.Distance(at, officerTarget.OfficerSpot))
                    officerTarget = nearest;
                if (officerTarget == null) brain.ResumePatrol();
                else if (brain.DispatchTarget != officerTarget.OfficerSpot) brain.Dispatch(officerTarget.OfficerSpot);
            }
            else if (brain.State != NpcState.Investigating)
            {
                if (inspecting.HasValue && brain.State != NpcState.OnSite) inspecting = null;
                var nearest = NearestIncident(at, out _);
                if (nearest != null)
                {
                    officerTarget = nearest;
                    brain.Dispatch(nearest.OfficerSpot);
                }
                else StartNextInspection();
            }

            var signal = officer.Step(dt, player, GainFor(officer), at);
            if (signal == NpcSignal.Arrived)
            {
                var target = officerTarget;
                officerTarget = null;
                if (target != null && !target.Resolved) OfficerArrived?.Invoke(target);
                if (officer.Brain.State == NpcState.OnSite && !StartNextInspection()) officer.Brain.ResumePatrol();
            }
            else if (signal == NpcSignal.Found && inspecting.HasValue)
            {
                var quest = inspecting.Value;
                inspecting = null;
                EvidenceFound?.Invoke(quest);
            }
            else if (signal == NpcSignal.Spotted) Notify(officer, attempt);
        }

        void StepResidents(float dt)
        {
            Vector2 station = HasOfficer ? (Vector2)officer.transform.position : Vector2.zero;
            if (residents == null) return;
            // 목격자는 한 번에 한 명만. 이미 신고하러 가는 주민이 있으면 나머지는 의심 99에서 멈춘다.
            NpcAgent reporter = null;
            foreach (var resident in residents)
                if (Active(resident) && resident.Brain.IsWitness) { reporter = resident; break; }
            foreach (var resident in residents)
            {
                if (!resident || !resident.isActiveAndEnabled || resident.IsOfficer) continue;
                resident.Brain.SuspicionCap = reporter && reporter != resident ? NpcTuning.WitnessWaitCap : 100;
                var before = resident.Brain.State;
                if (!HasOfficer && before == NpcState.Witness) continue;
                float remaining = hornUntil - (Now - dt);
                listeners.TryGetValue(resident, out float hornRate);
                bool hearing = remaining > 0 && hornRate > 0 &&
                    !resident.Brain.IsWitness && !resident.Brain.Incapacitated;
                var result = resident.Step(dt, player, GainFor(resident), station, holdDecay: hearing);
                if (before == NpcState.Sliding && resident.Brain.State == NpcState.Stunned)
                    ResidentStunned?.Invoke();
                if (before != NpcState.Witness && resident.Brain.State == NpcState.Witness)
                {
                    // 증거 치우기를 여러 명이 봤으면 먼저 본 한 명만 신고하러 간다.
                    if (attempt.Cleanup && HasReporter(attempt)) resident.Brain.ForgetReport();
                    else
                    {
                        resident.Witnessed = attempt;
                        WitnessStarted?.Invoke(resident);
                    }
                }
                else if (hearing)
                {
                    // 확성기만으로는 의심이 가득 차지 않는다.
                    float room = NpcTuning.MegaphoneSuspicionCap - resident.Brain.Suspicion;
                    if (room > 0) resident.Brain.RaiseSuspicion(Mathf.Min(hornRate * Mathf.Min(dt, remaining), room));
                }
                if (!reporter && resident.Brain.IsWitness) reporter = resident;
                if (result == NpcSignal.Report) Notify(resident, resident.Witnessed);
                else if (result == NpcSignal.Stopped) OnSlipStopped(resident);
            }
        }

        bool HasReporter(Attempt item)
        {
            foreach (var actor in residents)
                if (Active(actor) && actor.Witnessed == item && actor.Brain.IsWitness) return true;
            return false;
        }

        public event Action<string> AlertRaised;

        // 한 사건에는 들킴이 한 번만 찍히고, 같은 사건으로 달려가던 목격자는 잊는다.
        // 다른 주민의 의심은 그대로 두고, 진행 중이던 설치·치우기와 확성기 효과는 받는 쪽(Detected)과 여기서 끊는다.
        void Notify(NpcAgent source, Attempt incident)
        {
            if (incident == null || incident.Reported) return;
            incident.Reported = true;
            if (residents != null)
                foreach (var actor in residents)
                    if (Active(actor) && actor != source && actor.Witnessed == incident) actor.Brain.ForgetReport();
            StopHorn();
            Detected?.Invoke(source, incident.Quest);
            AlertRaised?.Invoke(source.IsOfficer ? "정의로에게 들켰습니다!" : "목격자가 정의로에게 신고했습니다!");
        }

        // 증거 발견처럼 목격과 무관한 들킴.
        public void RegisterStrike(NpcAgent source, NpcQuest? quest, string message)
        {
            StopHorn();
            Detected?.Invoke(source, quest);
            AlertRaised?.Invoke(message);
        }
    }
}
