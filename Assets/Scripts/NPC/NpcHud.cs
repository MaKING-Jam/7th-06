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

        // ---- 미니맵: 맵 전체(36×12유닛)를 그대로 줄인다 ----
        static readonly Rect MapArea = new Rect(0, 0, 196, 65);
        const float MapOpacity = .5f;
        SpriteRenderer townMap;
        bool mapLookedUp;

        static Vector2 MapPoint(Vector2 point) => new Vector2(
            MapArea.x + Mathf.Clamp01((point.x + 18) / 36) * MapArea.width,
            MapArea.yMax - Mathf.Clamp01((point.y + 5) / 12) * MapArea.height);

        static void Dot(Vector2 point, Color color, float size)
        {
            var p = MapPoint(point);
            Fill(new Rect(p.x - size / 2, p.y - size / 2, size, size), color);
        }

        // 미니맵 아이콘: 칸 없이 그림만 원래 밝기로 그린다(바탕 맵은 연하게 깔려 있다).
        // tint로 상태를 나타낸다. 흰색 = 그대로, 회색 반투명 = 쿨타임.
        static void Icon(Vector2 point, Texture texture, Rect uv, float size, Color tint)
        {
            if (!texture) { Dot(point, tint, size * .6f); return; }
            var p = MapPoint(point);
            float aspect = uv.width * texture.width / Mathf.Max(1, uv.height * texture.height);
            float w = aspect >= 1 ? size : size * aspect, h = aspect >= 1 ? size / aspect : size;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(new Rect(p.x - w / 2, p.y - h / 2, w, h), texture, uv);
            GUI.color = Color.white;
        }

        static void Icon(Vector2 point, Sprite sprite, float size, Color tint)
        {
            if (!sprite) { Dot(point, tint, size * .6f); return; }
            var t = sprite.texture;
            var r = sprite.textureRect;
            Icon(point, t, new Rect(r.x / t.width, r.y / t.height, r.width / t.width, r.height / t.height), size, tint);
        }

        // 나대용·정의로는 프로토타입처럼 흰 테두리 원으로 표시한다.
        static Texture2D disc;
        static void Circle(Vector2 point, Color color, float size)
        {
            if (!disc)
            {
                const int n = 32;
                disc = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * n / 2) / (n / 2f);
                    disc.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1 - d) * n / 2)));
                }
                disc.Apply(false, true);
            }
            var p = MapPoint(point);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(p.x - size / 2 - 1.5f, p.y - size / 2 - 1.5f, size + 3, size + 3), disc);
            GUI.color = color;
            GUI.DrawTexture(new Rect(p.x - size / 2, p.y - size / 2, size, size), disc);
            GUI.color = Color.white;
        }

        // 길을 실제로 막는 큰 장애물(분수대)만 회색으로 그린다.
        static void Block(Vector2 center, Vector2 size)
        {
            var min = MapPoint(center + new Vector2(-size.x, size.y) / 2);
            var max = MapPoint(center + new Vector2(size.x, -size.y) / 2);
            Fill(new Rect(min.x, min.y, max.x - min.x, max.y - min.y), new Color(.62f, .66f, .7f));
        }

        const float SightRadius = 3.7f;
        bool Night => game.CurrentRound == MakingJam.Core.Round.Night;
        Texture2D nightMask;

        bool VisibleAtNight(Vector2 point) => !Night ||
            (point - (Vector2)player.transform.position).sqrMagnitude < SightRadius * SightRadius;

        // 같은 월드 반경을 게임 화면과 미니맵에 투영한다. 밖은 윤곽만 남긴다.
        UnityEngine.UI.RawImage rescueShade;

        Rect NightUV(Rect area, Vector2 center, Vector2 radius)
        {
            if (!nightMask)
            {
                const int n = 256;
                nightMask = new Texture2D(n, n, TextureFormat.RGBA32, false)
                    { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var pixels = new Color32[n * n];
                for (int i = 0; i < pixels.Length; i++)
                {
                    var p = new Vector2(i % n + .5f, i / n + .5f) * (2f / n) - Vector2.one;
                    float t = Mathf.InverseLerp(.42f, .99f, p.magnitude);
                    pixels[i] = new Color(0.008f, .012f, .035f, Mathf.SmoothStep(0, .984f, t));
                }
                nightMask.SetPixels32(pixels);
                nightMask.Apply(false, true);
            }
            return new Rect(.5f + (area.xMin - center.x) / (2 * radius.x),
                .5f + (center.y - area.yMax) / (2 * radius.y),
                area.width / (2 * radius.x), area.height / (2 * radius.y));
        }

        void Shade(Rect area, Vector2 center, Vector2 radius)
        {
            if (!Night || Event.current.type != EventType.Repaint) return;
            var uv = NightUV(area, center, radius);
            GUI.DrawTextureWithTexCoords(area, nightMask, uv);
        }

        static Vector2 SightSize(Camera cam) =>
            new Vector2(Width / cam.aspect, Height) * (SightRadius / (2 * cam.orthographicSize));

        // IMGUI는 캔버스 위에 그려지므로 구출 중에는 패널 뒤에서 같은 야간 마스크를 사용한다.
        void LateUpdate()
        {
            bool active = Playing && Night && solving.HasValue && solving != NpcQuest.Banana;
            if (!active)
            {
                if (rescueShade && rescueShade.enabled) rescueShade.enabled = false;
                return;
            }
            var cam = Camera.main;
            if (!cam) return;
            if (!rescueShade)
            {
                var canvas = GameObject.Find("MiniGameCanvas");
                if (!canvas) return;
                var layer = new GameObject("Night Background", typeof(RectTransform), typeof(UnityEngine.UI.RawImage));
                rescueShade = layer.GetComponent<UnityEngine.UI.RawImage>();
                rescueShade.raycastTarget = false;
                var rect = rescueShade.rectTransform;
                rect.SetParent(canvas.transform, false);
                rect.SetAsFirstSibling();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            rescueShade.uvRect = NightUV(new Rect(0, 0, Width, Height),
                ScreenPoint(cam, player.transform.position), SightSize(cam));
            rescueShade.texture = nightMask;
            rescueShade.enabled = true;
        }

        void OnDisable()
        {
            if (rescueShade) rescueShade.enabled = false;
        }

        // 지도, 표식, 야간 시야에 같은 배율을 적용하고 아이템 카드와 아래 여백을 맞춘다.
        const float MapScale = 2.2f;

        void DrawCornerMap()
        {
            if (Event.current.type != EventType.Repaint) return;
            var previous = GUI.matrix;
            float scale = HudScale * MapScale;
            var origin = new Vector3(Screen.width - Side * HudScale - (MapArea.width + 6) * scale,
                Screen.height - Bottom * HudScale - (MapArea.height + 6) * scale, 0);
            // 테두리 판은 다른 HUD 판과 선 굵기가 같도록 HUD 배율로 그린다.
            GUI.matrix = Matrix4x4.Scale(new Vector3(HudScale, HudScale, 1));
            Panel(new Rect(origin.x / HudScale + (MapArea.x - 6) * MapScale, origin.y / HudScale + (MapArea.y - 6) * MapScale,
                (MapArea.width + 12) * MapScale, (MapArea.height + 12) * MapScale), Tone.Info);
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1));
            DrawMap();
            GUI.matrix = previous;
        }

        void DrawMap()
        {
            // 크림색 테두리 판(DrawCornerMap) 위에 맵 그림을 연하게 깐다.
            if (!mapLookedUp)
            {
                mapLookedUp = true;
                var town = GameObject.Find("Town Map");
                if (town) townMap = town.GetComponent<SpriteRenderer>();
            }
            var mapTexture = townMap && townMap.sprite ? townMap.sprite.texture : null;
            if (mapTexture)
            {
                // 맵 그림(36×12유닛)이 미니맵 범위와 같아서 그대로 줄여 연하게 깐다.
                GUI.color = new Color(1, 1, 1, MapOpacity);
                GUI.DrawTexture(MapArea, mapTexture, ScaleMode.StretchToFill);
                GUI.color = Color.white;
            }
            else
            {
                float third = MapArea.width / 36f;
                Fill(new Rect(MapArea.x, MapArea.y, third * 12.4f, MapArea.height), new Color(.2f, .42f, .24f));
                Fill(new Rect(MapArea.x + third * 12.4f, MapArea.y, third * 11.8f, MapArea.height), new Color(.42f, .38f, .36f));
                Fill(new Rect(MapArea.x + third * 24.2f, MapArea.y, third * 11.8f, MapArea.height), new Color(.48f, .38f, .22f));
            }
            // 맵 그림을 못 찾았을 때만 분수대를 따로 그린다.
            if (!mapTexture) Block(new Vector2(-13.6f, -1.5f), new Vector2(2.6f, 1.3f));
            foreach (var actor in director.Residents)
                if (actor && actor.isActiveAndEnabled && VisibleAtNight(actor.transform.position)) Dot(actor.transform.position, ResidentDot, 3);
            // 미션 아이콘: 고정 장치는 장치 그림(나무 위 고양이·사다리·풍선 노점), 바나나는 껍질.
            // 사고 중에는 깜빡이고, 증거 단계는 증거 그림, 쿨타임 중에는 회색으로 흐리게 보인다.
            var art = NpcArtLibrary.Load();
            bool blink = Mathf.FloorToInt(Time.unscaledTime * 3) % 2 == 0;
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                var quest = (NpcQuest)i;
                var trap = i > 0 ? traps[i - 1] : null;
                if (slot.Phase == Phase.Idle && !trap) continue;
                Vector2 at = slot.Phase == Phase.Idle ? (Vector2)trap.transform.position : slot.Site;
                if (!VisibleAtNight(at)) continue;
                if (slot.Phase == Phase.Incident && !blink) continue;
                var tint = slot.Phase == Phase.Idle && CooldownOf(quest) > 0 ? new Color(.6f, .6f, .6f, .55f) : Color.white;
                if (slot.Phase == Phase.Evidence && art)
                    Icon(at, art.Evidence(quest, 0), 13, tint);
                else if (quest == NpcQuest.Banana)
                    Icon(at, BananaIcon(), new Rect(0, 0, 1, 1), 13, tint);
                else
                {
                    var view = trap ? trap.transform.Find("Art") : null;
                    var sprite = view && view.TryGetComponent<SpriteRenderer>(out var r) ? r.sprite : null;
                    Icon(at, sprite, 16, tint);
                }
            }
            if (VisibleAtNight(director.Officer.transform.position))
                Circle(director.Officer.transform.position, Blue, 8);
            Shade(MapArea, MapPoint(player.transform.position),
                new Vector2(MapArea.width / 36, MapArea.height / 12) * SightRadius);
            Circle(player.transform.position, Coral, 8);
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

        void DrawAction(Camera cam, NpcQuest? target)
        {
            const float laneY = 444;
            const float timingNoteY = laneY - NoteHeight - NoteGap;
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
            if (Night)
                Shade(new Rect(0, 0, Width, Height), ScreenPoint(cam, player.transform.position), SightSize(cam));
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
            if (timing)
            {
                Note(Width / 2, timingNoteY, "노란 구간에서 Space", Tone.Plate);
                var lane = new Rect(Width / 2 - 165, laneY, 330, 26);
                Panel(lane, Tone.Info);
                Fill(new Rect(lane.x + 8 + 115, lane.y + 7, 84, 12), BarGold);
                Fill(new Rect(lane.x + 8 + 310 * TimingPosition, lane.y + 4, 4, 18), Outline);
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
                    if (Strikes >= 3) Note(Width / 2, 163, "들킴 3회 · 자작극이 발각됐습니다!", Tone.Warn, 460, 16);
                    return;
                }
                var cam = Camera.main;
                if (!cam) return;
                // 캔버스 구출 패널 앞에는 조작법만 표시한다.
                if (solving.HasValue && solving != NpcQuest.Banana)
                {
                    string guide = solving == NpcQuest.Cat ? "고양이 구출 · Space를 14번 연타하세요" :
                        solving == NpcQuest.Ladder ? "사다리 구출 · 왼쪽부터 방향키를 순서대로 누르세요" :
                        "풍선 구출 · Space를 누르고 손이 풍선에 닿으면 떼세요";
                    Note(Width / 2, 48, guide, Tone.Plate);
                    return;
                }
                var target = SpaceTarget();
                DrawActors(cam, target);
                DrawAction(cam, target);
                DrawCornerMap();
                DrawPlayHud();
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
