using UnityEngine;

namespace MakingJam.NPC
{
    public sealed partial class NpcTeamBridge
    {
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
                if (actor && actor.isActiveAndEnabled && !actor.Brain.WaitingToEnter && VisibleAtNight(actor.transform.position)) Dot(actor.transform.position, ResidentDot, 3);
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
    }
}
