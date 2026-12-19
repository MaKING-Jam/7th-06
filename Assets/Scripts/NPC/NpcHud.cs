using UnityEngine;

namespace MakingJam.NPC
{
    public sealed partial class NpcTeamBridge
    {
        GUIStyle caption;

        Texture2D bananaIcon;
        Sprite ringSprite;
        static readonly Color Ink = new Color(.045f, .075f, .15f, .94f);
        static readonly Color Gold = new Color(1f, .84f, .32f);
        static readonly Color Coral = new Color(1f, .36f, .33f);
        static readonly Color Blue = new Color(.26f, .72f, 1f);
        static readonly Color Mint = new Color(.45f, 1f, .78f);
        const float Width = 960, Height = 540;
        static readonly string[] DeviceNames = { "바나나", "고양이", "사다리", "풍선" };

        static void Fill(Rect area, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Label(float x, float y, float width, string text, Color tint)
        {
            Rect area = new Rect(Mathf.Clamp(x, 0, Width - width), y, width, 25);
            Fill(area, Ink);
            caption.normal.textColor = tint;
            GUI.Label(area, text, caption);
        }

        static Vector2 ScreenPoint(Camera cam, Vector2 point)
        {
            var v = cam.WorldToViewportPoint(point);
            return new Vector2(v.x * Width, (1 - v.y) * Height);
        }

        // ---- 월드 표시: 관객 원과 증거 ----
        Sprite Ring()
        {
            if (ringSprite) return ringSprite;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var data = new Color32[size * size];
            for (int i = 0; i < data.Length; i++)
            {
                float x = i % size + .5f - size / 2f, y = i / size + .5f - size / 2f;
                float r = Mathf.Sqrt(x * x + y * y);
                float edge = Mathf.Clamp01(1 - Mathf.Abs(r - (size / 2f - 3)) / 2.5f);
                float inside = r < size / 2f - 3 ? .16f : 0;
                data[i] = new Color32(255, 214, 82, (byte)(255 * Mathf.Max(edge, inside)));
            }
            texture.SetPixels32(data);
            texture.Apply(false, true);
            ringSprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size / 2f);
            return ringSprite;
        }

        SpriteRenderer WorldSprite(string label, int order)
        {
            var renderer = new GameObject(label).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            renderer.sortingOrder = order;
            renderer.enabled = false;
            return renderer;
        }

        void UpdateViews()
        {
            var art = NpcArtLibrary.Load();
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (!slot.Ring)
                {
                    slot.Ring = WorldSprite("Audience range " + DeviceNames[i], -900);
                    slot.Ring.sprite = Ring();
                    slot.EvidenceView = WorldSprite("Evidence " + DeviceNames[i], 0);
                }
                // 노란 원 안(150px)에 선 관객만 박수로 센다. 좌석과 같은 타원 비율.
                bool ring = slot.Phase == Phase.Incident && slot.Incident != null;
                slot.Ring.enabled = ring;
                if (ring)
                {
                    slot.Ring.transform.position = slot.Incident.Position;
                    float d = NpcTuning.AudienceRadius;
                    slot.Ring.transform.localScale = new Vector3(d, d * .8f, 1);
                }
                bool evidence = slot.Phase == Phase.Evidence && art;
                slot.EvidenceView.enabled = evidence;
                if (evidence)
                {
                    slot.EvidenceView.sprite = art.Evidence((NpcQuest)i, Mathf.FloorToInt(Time.time * 2));
                    slot.EvidenceView.transform.position = slot.Site;
                    slot.EvidenceView.transform.localScale = Vector3.one * .9f;
                    slot.EvidenceView.sortingOrder = Mathf.RoundToInt(-slot.Site.y * 100);
                }
            }
        }

        // ---- 미니맵: 맵 전체(36×12유닛)를 그대로 줄인다 ----
        static readonly Rect MapArea = new Rect(752, 434, 196, 65);

        static Vector2 MapPoint(Vector2 point) => new Vector2(
            MapArea.x + Mathf.Clamp01((point.x + 18) / 36) * MapArea.width,
            MapArea.yMax - Mathf.Clamp01((point.y + 5) / 12) * MapArea.height);

        static void Dot(Vector2 point, Color color, float size)
        {
            var p = MapPoint(point);
            Fill(new Rect(p.x - size / 2, p.y - size / 2, size, size), color);
        }

        // 속이 빈 네모: 아직 설치하지 않은 미션 자리
        static void Frame(Vector2 point, Color color, float size)
        {
            var p = MapPoint(point);
            var r = new Rect(p.x - size / 2, p.y - size / 2, size, size);
            Fill(new Rect(r.x, r.y, r.width, 1.5f), color);
            Fill(new Rect(r.x, r.yMax - 1.5f, r.width, 1.5f), color);
            Fill(new Rect(r.x, r.y, 1.5f, r.height), color);
            Fill(new Rect(r.xMax - 1.5f, r.y, 1.5f, r.height), color);
        }

        // 길을 실제로 막는 큰 장애물(분수대)만 회색으로 그린다.
        static void Block(Vector2 center, Vector2 size)
        {
            var min = MapPoint(center + new Vector2(-size.x, size.y) / 2);
            var max = MapPoint(center + new Vector2(size.x, -size.y) / 2);
            Fill(new Rect(min.x, min.y, max.x - min.x, max.y - min.y), new Color(.62f, .66f, .7f));
        }

        void DrawMap()
        {
            Fill(new Rect(MapArea.x - 6, MapArea.y - 6, MapArea.width + 12, MapArea.height + 12), Ink);
            float third = MapArea.width / 36f;
            Fill(new Rect(MapArea.x, MapArea.y, third * 12.4f, MapArea.height), new Color(.2f, .42f, .24f));
            Fill(new Rect(MapArea.x + third * 12.4f, MapArea.y, third * 11.8f, MapArea.height), new Color(.42f, .38f, .36f));
            Fill(new Rect(MapArea.x + third * 24.2f, MapArea.y, third * 11.8f, MapArea.height), new Color(.48f, .38f, .22f));
            Block(new Vector2(-13.6f, -1.5f), new Vector2(2.6f, 1.3f));
            foreach (var actor in director.Residents)
                if (actor && actor.isActiveAndEnabled) Dot(actor.transform.position, Color.white, 3);
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot.Phase == Phase.Idle)
                {
                    // 고양이·사다리·풍선 미션 자리는 항상 보인다. 쿨타임 중이면 회색.
                    var trap = i > 0 ? traps[i - 1] : null;
                    if (trap) Frame(trap.transform.position, CooldownOf((NpcQuest)i) > 0 ? Color.gray : Gold, 8);
                    continue;
                }
                Dot(slot.Site, slot.Phase == Phase.Incident ? Coral : slot.Phase == Phase.Evidence ? Mint : Gold, 7);
            }
            Dot(director.Officer.transform.position, Blue, 7);
            Dot(player.transform.position, Coral, 6);
        }

        static bool OnScreen(Camera cam, Vector2 point)
        {
            var v = cam.WorldToViewportPoint(point);
            return v.x > -.02f && v.x < 1.02f && v.y > -.02f && v.y < 1.1f;
        }

        void DrawActors(Camera cam)
        {
            foreach (var actor in director.Residents)
            {
                if (!actor || !actor.isActiveAndEnabled) continue;
                var state = actor.Brain.State;
                string text = state == NpcState.Witness ? "신고하러!" : state == NpcState.Stunned ? "기절" : null;
                if (text == null || !OnScreen(cam, actor.transform.position)) continue;
                Vector2 p = ScreenPoint(cam, actor.transform.position);
                Label(p.x - 32, p.y - 82, 64, text, state == NpcState.Witness ? Coral : Gold);
            }
            var officer = director.Officer;
            if (!OnScreen(cam, officer.transform.position)) return;
            var pos = ScreenPoint(cam, officer.transform.position);
            string title = officer.Brain.State switch
            {
                NpcState.Chasing => "!  추격",
                NpcState.Responding => "!  출동",
                NpcState.Searching => "?  수색",
                NpcState.Investigating => "?  증거 조사",
                NpcState.OnSite => "!  구출",
                _ => "정의로"
            };
            Label(pos.x - 46, pos.y - 98, 92, title, officer.Brain.State == NpcState.Patrol ? Blue : Coral);
        }

        // #21의 코드 픽셀 껍질. 미리보기와 설치 완료 표시에 같은 텍스처를 사용한다.
        void DrawPeel(Vector2 p, bool preview)
        {
            if (!bananaIcon)
            {
                string[] pixels = {
                    "       ##       ",
                    "      #oo#      ",
                    "      #yy#      ",
                    "      #wy#      ",
                    "     #wwyy#     ",
                    "    #wwyoyy#    ",
                    "  ##wwyy#oyy##  ",
                    "##wwyy#yy#oyyy##",
                    "#yyyoo#wy#oooyy#",
                    "######wyy###### ",
                    "    #wyy#       ",
                    "    #yo#        ",
                    "     ##         "
                };
                bananaIcon = new Texture2D(16, pixels.Length, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < pixels.Length; y++)
                for (int x = 0; x < pixels[y].Length; x++)
                    bananaIcon.SetPixel(x, pixels.Length - 1 - y, pixels[y][x] switch
                    {
                        '#' => new Color(.22f, .12f, .04f),
                        'o' => new Color(1f, .55f, .04f),
                        'y' => new Color(1f, .88f, .08f),
                        'w' => new Color(1f, 1f, .78f),
                        _ => Color.clear
                    });
                bananaIcon.Apply(false, true);
            }
            GUI.color = new Color(1, 1, 1, preview ? .55f : 1f);
            GUI.DrawTexture(new Rect(p.x - 16, p.y - 6, 32, 26), bananaIcon);
            GUI.color = Color.white;
        }

        void Bar(float x, float y, float width, float progress, Color color)
        {
            x = Mathf.Clamp(x, 0, Width - width);
            Fill(new Rect(x, y, width, 12), Ink);
            Fill(new Rect(x + 2, y + 2, (width - 4) * Mathf.Clamp01(progress), 8), color);
        }

        // 장치 위 상태 말풍선: Space 꾹 · 지나가길 기다리는 중 · 쿨타임 · 증거부터 치워야 해요
        string DeviceHint(int i, out Color tint)
        {
            var slot = slots[i];
            tint = Gold;
            switch (slot.Phase)
            {
                case Phase.Placed:
                    return i == 0 ? "밟기를 기다리는 중" : "지나가길 기다리는 중";
                case Phase.Slipping:
                    tint = Coral;
                    return "미끄러지는 중!";
                case Phase.Incident:
                    tint = Coral;
                    int audience = slot.Incident != null ? slot.Incident.Audience : 0;
                    return solving == (NpcQuest)i ? "구출 중" : $"Space 구출 · 관객 {audience}명";
                case Phase.Evidence:
                    tint = Mint;
                    return "Space 꾹 증거 치우기";
            }
            if (i == 0) return null;
            float wait = slot.ReadyAt - director.Now;
            tint = Color.white;
            return wait > 0 ? $"쿨타임 {Mathf.CeilToInt(wait)}초" : "Space 꾹 꾸미기";
        }

        void DrawAction(Camera cam)
        {
            if (placingBanana)
            {
                Vector2 p = ScreenPoint(cam, bananaPreview);
                DrawPeel(p, true);
                Bar(p.x - 45, p.y - 42, 90, (Time.time - startedAt) / BananaSeconds, Gold);
            }
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (i > 0 && !traps[i - 1]) continue;
                Vector2 world = i == 0 || slot.Phase != Phase.Idle ? slot.Site : (Vector2)traps[i - 1].transform.position;
                Vector2 p = ScreenPoint(cam, world);
                if (i == 0 && slot.Phase == Phase.Placed && director.TrapArmed) DrawPeel(p, false);
                string hint = DeviceHint(i, out var tint);
                if (hint == null) continue;
                // 고정 장치는 플레이어가 가까이 있을 때만 '꾸미기'를 띄워 화면을 덜 가린다.
                if (slot.Phase == Phase.Idle &&
                    Vector2.Distance(player.transform.position, world) > NpcTuning.Px(260)) continue;
                Label(p.x - 80, p.y + 26, 160, hint, tint);
                if (slot.Phase == Phase.Evidence && cleaning == (NpcQuest)i)
                    Bar(p.x - 60, p.y + 54, 120, cleanupProgress, Mint);
            }
            if (timing)
            {
                Label(323, 423, 314, "노란 구간에서 Space", Gold);
                Fill(new Rect(323, 448, 314, 18), Ink);
                Fill(new Rect(330 + 108, 451, 84, 12), Gold);
                Fill(new Rect(328 + 300 * TimingPosition, 448, 4, 18), Color.white);
            }
        }

        void OnGUI()
        {
            if (!game || !director || !director.Officer || Screen.height <= 0) return;
            if (caption == null)
            {
                caption = new GUIStyle(GUI.skin.label)
                    { font = GameFont.Get(), fontSize = 14, alignment = TextAnchor.MiddleCenter };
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
                string strikes = new string('●', Mathf.Min(3, Strikes)) + new string('○', Mathf.Max(0, 3 - Strikes));
                Label(10, 44, 230, $"들킴 {strikes}     관객 {director.AudienceCount}명", Strikes > 0 ? Coral : Color.white);
                if (director.GraceRemaining > 0) Label(10, 72, 230, "들킨 직후 · 잠깐 의심이 쌓이지 않음", Mint);
                if (Time.time < MessageUntil) Label(240, 78, 480, Message, Gold);
                var banana = slots[0];
                string peel = placingBanana ? "바나나 설치 중" :
                    banana.Phase == Phase.Placed && director.TrapArmed ? "E 꾹  바나나 옮기기" :
                    banana.Phase == Phase.Evidence ? "바나나 증거 남음" :
                    banana.Phase != Phase.Idle ? "바나나 사고" :
                    CooldownOf(NpcQuest.Banana) > 0 ? $"바나나 {Mathf.CeilToInt(CooldownOf(NpcQuest.Banana))}초" : "E 꾹  바나나";
                Label(0, 508, 960, $"WASD 이동     |     {peel}     |     Q 확성기     |     Space 꾹 꾸미기·증거 치우기     |     Space 구출", Color.white);
            }
            finally
            {
                GUI.matrix = matrix;
                GUI.color = tint;
            }
        }
    }
}
