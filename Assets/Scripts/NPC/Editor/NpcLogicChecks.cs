using System;
using UnityEditor;
using UnityEngine;

namespace MakingJam.NPC
{
    public static class NpcLogicChecks
    {
        [MenuItem("Tools/NPC/Run Logic Checks")]
        public static void Run()
        {
            CheckPatrol();
            CheckWitness();
            CheckOfficer();
            Debug.Log("NPC patrol, vision, report and dispatch checks passed.");
        }

        static void Require(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("NPC check failed: " + label);
        }

        static NpcSignal Step(PatrolBrain actor, bool visible = false, bool installing = false)
        {
            return actor.Tick(0.1f, visible, installing, Vector2.right * 3,
                1, 4, actor.Officer ? 250 : 100, 12, 0);
        }

        static void CheckPatrol()
        {
            var path = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            for (int seed = 0; seed < 10; seed++)
            {
                var actor = new PatrolBrain(false, Vector2.zero, path, seed);
                int visited = 0;
                for (int frame = 0; frame < 55; frame++)
                {
                    Step(actor);
                    for (int i = 0; i < path.Length; i++)
                        if (Vector2.Distance(actor.Position, path[i]) < 0.01f) visited |= 1 << i;
                }
                Require(visited == 15, "all waypoints");
            }
        }

        static void CheckWitness()
        {
            var a = new PatrolBrain(false, Vector2.zero, null, 0);
            var b = new PatrolBrain(false, Vector2.zero, null, 1);
            Require(a.InView(Vector2.right, 1, 60), "range boundary");
            Require(!a.InView(Vector2.left, 1, 60) && !a.InView(Vector2.up, 1, 60), "behind/side");
            Require(!a.InView(Vector2.right * 2, 1, 60), "outside");
            Step(a, true, true);
            Require(a.Suspicion == 10 && b.Suspicion == 0, "independent meters");
            Step(a);
            Require(a.Suspicion > 0 && a.Suspicion < 10, "decay");
            for (int i = 0; i < 10; i++)
                Require(Step(a, true, true) == NpcSignal.None, "no instant report");
            Require(a.State == NpcState.Witness, "witness");
            int reports = 0;
            for (int i = 0; i < 25; i++)
                if (Step(a, true, true) == NpcSignal.Report) reports++;
            Require(reports == 1 && a.State == NpcState.Patrol, "single report and return");
        }

        static void CheckOfficer()
        {
            var a = new PatrolBrain(true, Vector2.zero, null, 0);
            Step(a, true, true);
            Step(a, false, true);
            for (int i = 0; i < 3; i++)
                Require(Step(a, true, true) == NpcSignal.None, "continuous sight");
            Require(Step(a, true, true) == NpcSignal.Spotted, "officer detection");
            Require(Step(a, true, true) == NpcSignal.None, "no duplicate");
            a.Dispatch(Vector2.up);
            Step(a);
            a.ResumePatrol();
            Require(Step(a) == NpcSignal.None && a.State == NpcState.Patrol, "cancel");
            a.Dispatch(Vector2.right * 2);
            int arrivals = 0;
            for (int i = 0; i < 20; i++)
                if (Step(a) == NpcSignal.Arrived) arrivals++;
            Require(arrivals == 1 && a.State == NpcState.OnSite, "arrival once");
            a.ResetObservation();
            Require(a.State == NpcState.Patrol && a.Suspicion == 0, "reset");
        }
    }
}
