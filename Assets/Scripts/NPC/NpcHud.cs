using UnityEngine;

namespace MakingJam.NPC
{
    public sealed partial class NpcTeamBridge
    {
        GUIStyle caption;
        Font hudFont;
        static readonly Color Ink = new Color(.045f, .075f, .15f, .94f);
        static readonly Color Gold = new Color(1f, .84f, .32f);
        static readonly Color Coral = new Color(1f, .36f, .33f);
        static readonly Color Blue = new Color(.26f, .72f, 1f);
        const float Width = 960, Height = 540;

        static void Fill(Rect area, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Label(float x, float y, float width, string text, Color tint)
        {
            Rect area = new Rect(x, y, width, 25);
            Fill(area, Ink);
            caption.normal.textColor = tint;
            GUI.Label(area, text, caption);
        }

        static Vector2 ScreenPoint(Camera cam, Vector2 point)
        {
            var v = cam.WorldToViewportPoint(point);
            return new Vector2(v.x * Width, (1 - v.y) * Height);
        }

        static void Dot(Vector2 point, Color color, float size)
        {
            float x = 745 + Mathf.Clamp01((point.x + 18) / 36) * 196;
            float y = 486 - Mathf.Clamp01((point.y + 4) / 8) * 52;
            Fill(new Rect(x - size / 2, y - size / 2, size, size), color);
        }

        void DrawMap()
        {
            Fill(new Rect(738, 427, 210, 67), Ink);
            for (int i = 0; i < 3; i++)
                Fill(new Rect(745 + i * 66, 434, 64, 52), i == 0 ? new Color(.15f,.34f,.27f) :
                    i == 1 ? new Color(.23f,.26f,.37f) : new Color(.38f,.29f,.22f));
            foreach (var actor in director.Residents)
                if (actor && actor.isActiveAndEnabled) Dot(actor.transform.position, Color.white, 4);
            if (armed.HasValue) Dot(site, Gold, 9);
            Dot(director.Officer.transform.position, Blue, 7);
            Dot(player.transform.position, Coral, 6);
        }

        void DrawActors(Camera cam)
        {
            foreach (var actor in director.Residents)
            {
                if (!actor || !actor.isActiveAndEnabled) continue;
                var state = actor.Brain.State;
                if (state != NpcState.Witness && state != NpcState.Victim) continue;
                Vector2 p = ScreenPoint(cam, actor.transform.position);
                Label(p.x - 23, p.y - 55, 46, state == NpcState.Witness ? "신고!" : "사고", Coral);
            }
            var officer = director.Officer;
            var pos = ScreenPoint(cam, officer.transform.position);
            string title = officer.Brain.State switch
            {
                NpcState.Chasing => "!  추격",
                NpcState.Responding => "!  출동",
                NpcState.Searching => "?  조사 중",
                _ => "정의로"
            };
            Label(pos.x - 42, pos.y - 60, 84, title, officer.Brain.State == NpcState.Patrol ? Blue : Coral);
        }

        void DrawAction(Camera cam)
        {
            if (armed.HasValue)
            {
                Vector2 p = ScreenPoint(cam, site);
                if (armed == NpcQuest.Banana) Fill(new Rect(p.x - 9, p.y - 4, 18, 8), Gold);
                string hint = director.IncidentActive ? (solving ? "구출 중" : "Space  구출") : "주민 기다리는 중";
                Label(p.x - 68, p.y + 14, 136, hint, Gold);
            }
            if (timing || placingBanana || cleanupAt > 0)
            {
                Label(323, 423, 314, timing ? "노란 구간에서 Space" : placingBanana ? "바나나 설치 중" : "증거 치우는 중", Gold);
                Fill(new Rect(323, 448, 314, 18), Ink);
                if (timing)
                {
                    Fill(new Rect(330 + 108, 451, 84, 12), Gold);
                    Fill(new Rect(328 + 300 * TimingPosition, 448, 4, 18), Color.white);
                }
                else
                {
                    float progress = placingBanana ? (Time.time - startedAt) / .55f : (Time.time - cleanupAt) / .8f;
                    Fill(new Rect(330, 451, 300 * Mathf.Clamp01(progress), 12), Blue);
                }
            }
        }

        void OnGUI()
        {
            if (!game || !director || !director.Officer || Screen.height <= 0) return;
            if (caption == null)
            {
                hudFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 16);
                caption = new GUIStyle(GUI.skin.label) { font = hudFont, fontSize = 14, alignment = TextAnchor.MiddleCenter };
            }
            var matrix = GUI.matrix;
            var tint = GUI.color;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / Width, Screen.height / Height, 1));
            try
            {
                if (!Playing)
                {
                    if (Strikes >= 3) Label(318, 163, 324, "들킴 3회 · 자작극이 발각됐습니다!", Coral);
                    return;
                }
                var cam = Camera.main;
                if (!cam) return;
                DrawActors(cam);
                DrawAction(cam);
                DrawMap();
                Label(10, 44, 200, $"들킴  {Strikes} / 3     관객  {director.AudienceCount}명", Color.white);
                if (Time.time < MessageUntil) Label(240, 78, 480, Message, Gold);
                string banana = ready[0] > Time.time ? $"바나나 {Mathf.CeilToInt(ready[0] - Time.time)}초" : "E 꾹  바나나";
                Label(0, 508, 960, $"WASD 이동     |     {banana}     |     Q 확성기     |     Space 꾹 설치·증거 치우기     |     Space 구출", Color.white);
            }
            finally
            {
                GUI.matrix = matrix;
                GUI.color = tint;
            }
        }
    }
}
