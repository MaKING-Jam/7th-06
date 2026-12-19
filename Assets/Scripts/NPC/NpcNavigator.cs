using System;
using System.Collections.Generic;
using UnityEngine;

namespace MakingJam.NPC
{
    // One instance per agent: the instance holds that agent's cached path.
    internal sealed class NpcNavigator
    {
        const int H = 20, N = H * 2 + 1, Cells = N * N, MaxExpand = 900;
        const float FailCooldown = 0.5f, RepathInterval = 0.25f, Diag = 1.41421356f;
        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static readonly int[] DY = { 0, 0, 1, -1, 1, -1, 1, -1 };

        readonly float[] g = new float[Cells];
        readonly int[] parent = new int[Cells];
        readonly int[] open = new int[Cells];
        readonly byte[] state = new byte[Cells]; // 0 unseen, 1 open, 2 closed
        readonly byte[] walk = new byte[Cells];  // 0 unknown, 1 free, 2 blocked
        readonly List<Vector2> path = new List<Vector2>(64);

        int idx;
        float cell = 0.25f, radius, nextPlan, failUntil;
        Vector2 origin, pathGoal;
        LayerMask walls;

        public Vector2 Next(Vector2 from, Vector2 goal, LayerMask walls, float radius)
        {
            this.walls = walls;
            this.radius = Mathf.Max(radius, 0.01f);
            if (Clear(from, goal, 0.08f)) { path.Clear(); idx = 0; return goal; }

            float t = Time.time;
            bool have = idx < path.Count;
            float repath = Mathf.Max(cell * 2f, 0.5f);
            bool moved = have && (goal - pathGoal).sqrMagnitude > repath * repath;
            Vector2 w;
            if (have && (!moved || t < nextPlan) && TryFollow(from, out w)) return w;
            if (t < failUntil) return from;

            nextPlan = t + RepathInterval;
            if (Plan(from, goal) && TryFollow(from, out w)) return w;
            path.Clear(); idx = 0;
            failUntil = t + FailCooldown;
            return from; // hold position rather than push into a wall
        }

        bool TryFollow(Vector2 from, out Vector2 w)
        {
            const float reach = 0.001f;
            while (idx < path.Count && (path[idx] - from).sqrMagnitude < reach * reach) idx++;
            // Follow planned corners in order. A grazing shortcut can strand a body at a wall.
            if (idx < path.Count && Clear(from, path[idx])) { w = path[idx]; return true; }
            w = from;
            return false;
        }

        bool Plan(Vector2 from, Vector2 goal)
        {
            cell = Mathf.Max(radius, 0.05f); // spacing <= radius: overlap circles leave no gaps
            origin = from - new Vector2(H * cell, H * cell);
            Array.Clear(state, 0, Cells);
            Array.Clear(walk, 0, Cells);

            int gx = Mathf.Clamp(Mathf.RoundToInt((goal.x - origin.x) / cell), 0, N - 1);
            int gy = Mathf.Clamp(Mathf.RoundToInt((goal.y - origin.y) / cell), 0, N - 1);
            int goalI = gx + gy * N, s = H + H * N, best = s, oc = 1, expanded = 0;
            float bestH = Heur(s, gx, gy);
            g[s] = 0f; parent[s] = -1; state[s] = 1; open[0] = s;

            while (oc > 0 && expanded++ < MaxExpand)
            {
                int bi = 0; float bf = float.MaxValue;
                for (int k = 0; k < oc; k++)
                {
                    float f = g[open[k]] + Heur(open[k], gx, gy);
                    if (f < bf) { bf = f; bi = k; }
                }
                int c = open[bi];
                open[bi] = open[--oc];
                state[c] = 2;
                float h = Heur(c, gx, gy);
                if (h < bestH) { bestH = h; best = c; }
                if (c == goalI) break;

                int cx = c % N, cy = c / N;
                for (int d = 0; d < 8; d++)
                {
                    int nx = cx + DX[d], ny = cy + DY[d];
                    if (nx < 0 || ny < 0 || nx >= N || ny >= N) continue;
                    int n = nx + ny * N;
                    if (state[n] == 2 || !Walk(nx, ny)) continue;
                    if (d >= 4 && (!Walk(nx, cy) || !Walk(cx, ny))) continue; // no corner cutting
                    float ng = g[c] + (d < 4 ? 1f : Diag);
                    if (state[n] == 1 && ng >= g[n]) continue;
                    g[n] = ng; parent[n] = c;
                    if (state[n] != 1) { state[n] = 1; open[oc++] = n; }
                }
            }

            if (best == s) return false;
            path.Clear();
            for (int c = best; c != s; c = parent[c]) path.Add(Center(c));
            path.Reverse();
            idx = 0;
            pathGoal = goal;
            return true;
        }

        bool Walk(int x, int y)
        {
            int i = x + y * N;
            if (walk[i] == 0)
                walk[i] = Physics2D.OverlapCircle(Center(i), radius + 0.08f, walls) != null ? (byte)2 : (byte)1;
            return walk[i] == 1;
        }

        Vector2 Center(int i) => origin + new Vector2(i % N, i / N) * cell;

        static float Heur(int i, int gx, int gy)
        {
            int dx = Mathf.Abs(i % N - gx), dy = Mathf.Abs(i / N - gy);
            return Mathf.Max(dx, dy) + (Diag - 1f) * Mathf.Min(dx, dy);
        }

        bool Clear(Vector2 a, Vector2 b, float margin = 0)
        {
            Vector2 d = b - a;
            float m = d.magnitude;
            if (m < 1e-4f) return true;
            return !Physics2D.CircleCast(a, radius + margin, d / m, m, walls);
        }
    }
}
