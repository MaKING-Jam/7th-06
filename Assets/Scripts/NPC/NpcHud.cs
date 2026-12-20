using MakingJam.Core;
using UnityEngine;

namespace MakingJam.NPC
{
    public sealed partial class NpcTeamBridge
    {
        GUIStyle caption;

        Texture2D bananaIcon;
        Sprite ringSprite;
        static readonly Color Gold = new Color(1f, .84f, .32f);
        static readonly Color Coral = new Color(1f, .36f, .33f);
        static readonly Color Blue = new Color(.26f, .72f, 1f);
        // 미니맵 주민 점: 흰 점보다 눈에 덜 띄는 연회색
        static readonly Color ResidentDot = new Color(.55f, .57f, .61f);
        const float Width = 960, Height = 540;
        static readonly string[] DeviceNames = { "바나나", "고양이", "사다리", "풍선" };

        static void Fill(Rect area, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        // 알림 판. 예전 좌표(x, width)의 가운데에 글자 길이만큼만 그린다.
        void Label(float x, float y, float width, string text, Tone tone) =>
            Note(x + width / 2, y, text, tone, width);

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
                float inside = r < size / 2f - 3 ? .055f : 0;
                data[i] = new Color32(255, 205, 123, (byte)(255 * Mathf.Max(edge * .76f, inside)));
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

        static bool OnScreen(Camera cam, Vector2 point)
        {
            var v = cam.WorldToViewportPoint(point);
            return v.x > -.02f && v.x < 1.02f && v.y > -.02f && v.y < 1.1f;
        }

        GUIStyle nameStyle;
        Rect heroBounds, officerBounds, inspectionBounds;

        static Rect ActorBounds(Vector2 feet, Vector2 label) =>
            Rect.MinMaxRect(feet.x - 40, Mathf.Min(feet.y - 76, label.y - 4),
                feet.x + 40, Mathf.Max(feet.y, label.y + 26));

        void NameAt(Vector2 feet, string text, Color color)
        {
            nameStyle ??= new GUIStyle(caption) { fontStyle = FontStyle.Bold, fontSize = 15 };
            Outlined(new Rect(feet.x - 40, feet.y + 1, 80, 21), text, nameStyle, color, CreamText);
        }

        void DrawActors(Camera cam, NpcQuest? target)
        {
            // 주민의 의심·신고·기절은 NpcView의 게이지·아이콘·기절 그림이 보여 준다.
            var officer = director.Officer;
            var hero = ScreenPoint(cam, player.transform.position);
            var pos = ScreenPoint(cam, officer.transform.position);
            var heroFeet = hero;
            var policeLabel = pos;
            officerBounds = inspectionBounds = default;
            bool visible = OnScreen(cam, officer.transform.position) && VisibleAtNight(officer.transform.position);
            // 두 사람이 겹치면 뒤쪽 인물의 이름만 머리 위로 옮긴다.
            if (visible && Mathf.Abs(hero.x - pos.x) < 56 && Mathf.Abs(hero.y - pos.y) < 88)
            {
                float lift = Height / (2 * cam.orthographicSize) * (hero.y <= pos.y ? 1.2f : 1.7f) + 24;
                if (hero.y <= pos.y) hero.y -= lift;
                else policeLabel.y -= lift;
            }
            if (target.HasValue)
            {
                Vector2 marker = ScreenPoint(cam, InteractionPoint((int)target.Value));
                if (Mathf.Abs(marker.x - hero.x) < 56 && Mathf.Abs(marker.y - hero.y - 11) < 28)
                    hero.y = marker.y + 18;
                if (Mathf.Abs(marker.x - policeLabel.x) < 56 && Mathf.Abs(marker.y - policeLabel.y - 11) < 28)
                    policeLabel.y = marker.y - 98;
            }
            heroBounds = ActorBounds(heroFeet, hero);
            NameAt(hero, "나대용", new Color(.93f, .035f, .055f));
            if (!visible) return;
            officerBounds = ActorBounds(pos, policeLabel);
            NameAt(policeLabel, "정의로", new Color(.025f, .27f, .95f));
            if (officer.Brain.Examining && director.Inspecting.HasValue)
                inspectionBounds = Note(pos.x, pos.y - 112, "조사 중", Tone.Plate, 100, 12, compact: true);
        }


        // #21의 코드 픽셀 껍질. 미리보기와 설치 완료 표시에 같은 텍스처를 사용한다.
        Texture2D BananaIcon()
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
            return bananaIcon;
        }

        void DrawPeel(Vector2 p, bool preview)
        {
            BananaIcon();
            GUI.color = new Color(1, 1, 1, preview ? .55f : 1f);
            GUI.DrawTexture(new Rect(p.x - 16, p.y - 6, 32, 26), bananaIcon);
            GUI.color = Color.white;
        }

        // 발밑 중앙은 비워 두고 네 모서리만 표시한다.
        static void GroundMarker(Vector2 point, bool ready = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            var matrix = GUI.matrix;
            var tint = GUI.color;
            Vector2 foot = matrix.MultiplyPoint3x4(point);
            float scale = Mathf.Min(Screen.width / Width, Screen.height / Height);
            float halfWidth = Mathf.Round((ready ? 23 : 26) * scale);
            float halfHeight = Mathf.Round((ready ? 13 : 15) * scale);
            float stroke = Mathf.Max(2, Mathf.Round((ready ? 4 : 3) * scale));
            float length = Mathf.Max(4, Mathf.Round(12 * scale));
            float depth = Mathf.Max(3, Mathf.Round(8 * scale));
            float edge = Mathf.Max(1, Mathf.Round(1.4f * scale));
            Color accent = ready ? new Color32(72, 255, 184, 255) : new Color32(255, 212, 84, 255);
            GUI.matrix = Matrix4x4.identity;
            for (int i = 0; i < 4; i++)
            {
                bool left = (i & 1) == 0, top = (i & 2) == 0;
                float x = Mathf.Round(foot.x) + (left ? -halfWidth : halfWidth);
                float y = Mathf.Round(foot.y) + (top ? -halfHeight : halfHeight);
                var horizontal = new Rect(left ? x : x - length, top ? y : y - stroke, length, stroke);
                var vertical = new Rect(left ? x : x - stroke, top ? y : y - depth, stroke, depth);
                // 밝은 길과 어두운 잔디 모두에서 보이도록 남색으로 둘러싼다.
                Fill(new Rect(horizontal.x - edge, horizontal.y - edge, length + 2 * edge, stroke + 2 * edge), Outline);
                Fill(new Rect(vertical.x - edge, vertical.y - edge, stroke + 2 * edge, depth + 2 * edge), Outline);
                Fill(horizontal, accent);
                Fill(vertical, accent);
            }
            GUI.color = tint;
            GUI.matrix = matrix;
        }

        // 대상 아래를 먼저 시도하고 이름표, 조사 안내, 고정 HUD를 피한다.
        Rect PlaceHint(Rect area, Vector2 point)
        {
            bool Clear(Rect r) => r.yMin >= 96 && r.yMax <= Height - 12 &&
                !r.Overlaps(heroBounds) && !r.Overlaps(officerBounds) && !r.Overlaps(inspectionBounds) &&
                !(r.xMin < 162 && r.yMax > Height - 112) &&
                !(r.xMax > Width - 290 && r.yMax > Height - 182);

            area.y = Mathf.Max(point.y + 28, heroBounds.yMax + 5);
            if (Clear(area)) return area;
            area.y = Mathf.Min(point.y - 88, heroBounds.yMin - 5) - area.height;
            if (Clear(area)) return area;
            for (int side = 0; side < 2; side++)
            {
                bool left = (point.x > Width / 2) == (side == 0);
                area.x = left ? Mathf.Min(point.x - 52, heroBounds.xMin - 6) - area.width :
                    Mathf.Max(point.x + 52, heroBounds.xMax + 6);
                area.y = Mathf.Clamp(point.y - 48, 100, Height - 184 - area.height);
                if (area.xMin > 6 && area.xMax < Width - 6 && Clear(area)) return area;
            }
            area.center = new Vector2(Width / 2, Height - 40);
            return area;
        }

        string DeviceHint(int i, out Tone tone)
        {
            var slot = slots[i];
            tone = Tone.Info;
            switch (slot.Phase)
            {
                case Phase.Placed:
                    return i == 0 ? "밟기 대기 중" : "주민 대기 중";
                case Phase.Slipping:
                    tone = Tone.Warn;
                    return "미끄러지는 중!";
                case Phase.Incident:
                    tone = Tone.Warn;
                    int audience = slot.Incident != null ? slot.Incident.Audience : 0;
                    return solving == (NpcQuest)i ? "구출 중" : $"Space 구출 · 관객 {audience}명";
                case Phase.Evidence:
                    tone = Tone.Good;
                    return "Space 꾹 증거 치우기";
            }
            if (i == 0) return null;
            float wait = slot.ReadyAt - director.Now;
            return wait > 0 ? $"쿨타임 {Mathf.CeilToInt(wait)}초" : "Space 꾹 연출하기";
        }

        // 사고마다 그 자리에 모인 관객 수를 띄운다. 지금 고른 사고는 아래 구출 안내에 함께 적는다.
        void DrawAudience(Camera cam, NpcQuest? target)
        {
            bool hinted = target.HasValue && !timing && !placingBanana;
            for (int i = 0; i < slots.Length; i++)
            {
                if (i > 0 && !traps[i - 1]) continue;
                var slot = slots[i];
                if (slot.Phase != Phase.Incident || slot.Incident == null) continue;
                if (hinted && target == (NpcQuest)i) continue;
                Vector2 world = InteractionPoint(i);
                if (!VisibleAtNight(world) || !OnScreen(cam, world)) continue;
                Vector2 p = ScreenPoint(cam, world);
                Note(p.x, p.y, $"관객 {slot.Incident.Audience}명", Tone.Info, 120, 12, compact: true, nearTarget: true);
            }
        }

        void DrawAction(Camera cam, NpcQuest? target)
        {
            if (placingBanana) DrawPeel(ScreenPoint(cam, bananaPreview), true);
            for (int i = 0; i < slots.Length; i++)
            {
                if (i > 0 && !traps[i - 1]) continue;
                var slot = slots[i];
                Vector2 world = InteractionPoint(i);
                if (!VisibleAtNight(world) || !OnScreen(cam, world)) continue;
                Vector2 p = ScreenPoint(cam, world);
                if (i == 0 && slot.Phase == Phase.Placed && director.TrapArmed) DrawPeel(p, false);
                if (timing || placingBanana || target == (NpcQuest)i) continue;
                if (target.HasValue && (ScreenPoint(cam, InteractionPoint((int)target.Value)) - p).sqrMagnitude < 54 * 54)
                    continue;
                if (slot.Phase == Phase.Incident || slot.Phase == Phase.Evidence ||
                    (i > 0 && slot.Phase == Phase.Idle && slot.ReadyAt <= director.Now &&
                     Vector2.Distance(player.transform.position, world) <= NpcTuning.Px(260)))
                    GroundMarker(p);
            }
            DrawAudience(cam, target);
            if (target.HasValue && !timing && !placingBanana)
            {
                int i = (int)target.Value;
                var slot = slots[i];
                Vector2 world = InteractionPoint(i);
                if (VisibleAtNight(world))
                {
                    string hint = DeviceHint(i, out var tone);
                    float progress = cleaning == target ? cleanupProgress :
                        slot.Installer ? slot.Installer.Progress : 0f;
                    if (slot.Phase == Phase.Evidence || slot.Phase == Phase.Incident ||
                        (slot.Phase == Phase.Idle && slot.ReadyAt <= director.Now))
                        GroundMarker(ScreenPoint(cam, world), ready: true);
                    Vector2 anchor = ScreenPoint(cam, world);
                    Note(anchor.x, anchor.y, $"{DeviceNames[i]}  ·  {hint}", tone, 310, 15, progress,
                        compact: true, nearTarget: true);
                }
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
                    // 챌린지 모드는 결과 카드에 같은 내용을 보여 준다.
                    if (Strikes >= 3 && game.Mode != GameMode.Challenge)
                        Note(Width / 2, 163, "들킴 3회 · 자작극이 발각됐습니다!", Tone.Warn, 460, 16);
                    return;
                }
                var cam = Camera.main;
                if (!cam) return;
                // 장치 구출 미니게임은 각자 판(조작법 포함)을 그린다. 밤 시야는 LateUpdate의 UGUI 층이 판 뒤에 깐다.
                if (solving.HasValue)
                {
                    if (timing || bananaGrade != null) DrawTimingBoard();
                    return;
                }
                var target = SpaceTarget();
                DrawActors(cam, target);
                DrawAction(cam, target);
                DrawCornerMap();
                DrawPlayHud();
                DrawChallengeHud();
                if (Event.current.type != EventType.Repaint) return;
                bool observed = director.ObserverCount > 0 && !director.Frozen;
                if (observed)
                {
                    var red = new Color(1f, .14f, .12f, director.OfficerObserving ? .85f : .55f);
                    Fill(new Rect(0, 0, Width, 4), red);
                    Fill(new Rect(0, Height - 4, Width, 4), red);
                    Fill(new Rect(0, 4, 4, Height - 8), red);
                    Fill(new Rect(Width - 4, 4, 4, Height - 8), red);
                }
                int witnesses = 0;
                foreach (var actor in director.Residents)
                    if (actor && actor.isActiveAndEnabled && actor.Brain.State == NpcState.Witness) witnesses++;
                float right = Width - Side * HudScale * Width / Screen.width;
                float bottom = Height - (Bottom + (MapArea.height + 12) * MapScale) * HudScale * Height / Screen.height - NoteGap;
                if (observed || witnesses > 0)
                {
                    string watch = observed ? (director.OfficerObserving ? $"정의로 포함 {director.ObserverCount}명 주시 중"
                        : $"{director.ObserverCount}명 주시 중") : "";
                    string report = witnesses > 0 ? $"{witnesses}명 신고 중" : "";
                    string warning = observed && witnesses > 0 ? watch + " · " + report : watch + report;
                    bottom = Toast(right, bottom, warning, true);
                }
                float comboRemaining = comboUntil - Time.time;
                if (comboRemaining > 0)
                    bottom = Toast(right, bottom, comboMessage, false, Mathf.Clamp01(comboRemaining / .3f));
                float remaining = MessageUntil - Time.time;
                if (remaining > 0) Toast(right, bottom, Message, false, Mathf.Clamp01(remaining / .3f));
            }
            finally
            {
                GUI.matrix = matrix;
                GUI.color = tint;
            }
        }
    }
}
