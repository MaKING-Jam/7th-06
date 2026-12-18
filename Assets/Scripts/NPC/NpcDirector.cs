using System;
using UnityEngine;

namespace MakingJam.NPC
{
    // Attach one director to the scene. The game owns strike count and quest resolution.
    public sealed class NpcDirector : MonoBehaviour
    {
        [SerializeField] Transform player;
        [SerializeField] NpcAgent officer;
        [SerializeField] NpcAgent[] residents;
        [SerializeField, Min(0)] float dispatchDelay = 6f;

        public event Action<NpcAgent> Detected;
        public event Action<Vector2> OfficerArrived;
        public bool IncidentActive { get; private set; }
        public bool Installing { get; private set; }
        public NpcAgent Officer => officer;
        public Transform Player { get => player; set => player = value; }

        bool HasOfficer => officer && officer.IsOfficer && officer.isActiveAndEnabled;
        float pending;
        float multiplier = 1;
        Vector2 destination;
        // Witnesses can reach the officer after a new installation has begun.
        internal sealed class Attempt { public bool Reported; }
        Attempt attempt = new Attempt();

        public void Bind(Transform target, NpcAgent police, params NpcAgent[] citizens)
        {
            EndIncident();
            SetInstalling(false);
            player = target;
            officer = police;
            residents = citizens;
            if (officer && officer.IsOfficer) officer.Brain?.ResetObservation();
            if (residents == null) return;
            foreach (var resident in residents)
            {
                if (!resident) continue;
                resident.Witnessed = null;
                resident.Brain?.ResetObservation();
            }
        }

        public void SetInstalling(bool active, float suspicionMultiplier = 1)
        {
            if (active && !Installing)
            {
                attempt = new Attempt();
                if (HasOfficer) officer.Brain?.BeginAction();
                if (residents != null)
                    foreach (var resident in residents)
                        if (resident) resident.Brain?.BeginAction();
            }
            Installing = active;
            multiplier = Mathf.Max(0, suspicionMultiplier);
        }

        // Only one rescue can be active. Return false rather than overwrite its location.
        public bool BeginIncident(Vector2 position)
        {
            if (IncidentActive || !HasOfficer) return false;
            destination = position;
            pending = dispatchDelay;
            IncidentActive = true;
            return true;
        }

        public void EndIncident()
        {
            IncidentActive = false;
            if (officer && officer.Brain != null) officer.Brain.ResumePatrol();
        }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0) return;
            float dt = Time.deltaTime;
            if (HasOfficer) StepOfficer(dt);
            else if (IncidentActive) EndIncident();
            StepResidents(dt);
        }

        void StepOfficer(float dt)
        {
            if (IncidentActive && officer.Brain.State == NpcState.Patrol)
            {
                pending -= dt;
                if (pending <= 0) officer.Brain.Dispatch(destination);
            }

            var signal = officer.Step(dt, player, Installing, officer.transform.position, multiplier);
            if (signal == NpcSignal.Arrived) OfficerArrived?.Invoke(destination);
            if (signal == NpcSignal.Spotted) Notify(officer, attempt);
        }

        void StepResidents(float dt)
        {
            Vector2 station = HasOfficer ? (Vector2)officer.transform.position : Vector2.zero;
            if (residents == null) return;
            foreach (var resident in residents)
            {
                if (!resident || !resident.isActiveAndEnabled || resident.IsOfficer) continue;
                var before = resident.Brain.State;
                if (!HasOfficer && before == NpcState.Witness) continue;
                var result = resident.Step(dt, player, Installing, station, multiplier);
                if (before != NpcState.Witness && resident.Brain.State == NpcState.Witness)
                    resident.Witnessed = attempt;
                if (result == NpcSignal.Report)
                    Notify(resident, resident.Witnessed);
            }
        }

        void Notify(NpcAgent source, Attempt incident)
        {
            if (incident == null || incident.Reported) return;
            incident.Reported = true;
            Detected?.Invoke(source);
        }
    }
}
