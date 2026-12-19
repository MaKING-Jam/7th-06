using UnityEngine;

namespace MakingJam.NPC
{
    // 주민·정의로의 웹툰 스프라이트와 시야 부채꼴, 머리 위 의심 게이지·아이콘을 그린다.
    [RequireComponent(typeof(NpcAgent))]
    public sealed class NpcView : MonoBehaviour
    {
        NpcAgent agent;
        SpriteRenderer cone, gauge, track, body;
        [Tooltip("-1이면 생성 순서에 따라 주민 7종을 돌아가며 쓴다.")]
        [SerializeField] int skinIndex = -1;
        static int nextSkin;
        NpcArtLibrary.Skin skin;
        Transform marker;
        Sprite sector, pixel;
        Texture2D mask;

        public NpcArtLibrary.Skin Skin => skin;

        SpriteRenderer Part(string partName, Sprite sprite, int order)
        {
            var part = new GameObject(partName).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.sprite = sprite;
            part.sortingOrder = order;
            return part;
        }

        public void SetSkin(int index)
        {
            skinIndex = index;
            var art = NpcArtLibrary.Load();
            if (!art || agent == null || agent.IsOfficer || art.residents.Length == 0) return;
            skin = art.residents[Mathf.Abs(index) % art.residents.Length];
        }

        static Texture2D Mask(float angle, out Sprite sprite)
        {
            // Fade just the outer pixel instead of magnifying a binary edge.
            const int size = 384;
            const float radius = size / 2f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            float half = angle * Mathf.Deg2Rad * 0.5f;
            float sine = Mathf.Sin(half), cosine = Mathf.Cos(half);
            var data = new Color32[size * size];
            for (int i = 0; i < data.Length; i++)
            {
                float x = i % size + 0.5f - radius;
                float y = i / size + 0.5f - radius;
                float arc = radius - Mathf.Sqrt(x * x + y * y);
                float side = angle >= 360 ? radius : x * sine - Mathf.Abs(y) * cosine;
                float coverage = Mathf.Clamp01(Mathf.Min(arc, side) + 0.5f);
                data[i] = new Color32(255, 255, 255, (byte)(255 * coverage));
            }
            texture.SetPixels32(data);
            texture.Apply(true, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f,
                size / 2f, 0, SpriteMeshType.FullRect);
            return texture;
        }

        void Awake()
        {
            agent = GetComponent<NpcAgent>();
            marker = transform.Find("Marker");
            var art = NpcArtLibrary.Load();
            if (art)
            {
                if (agent.IsOfficer) skin = art.officer;
                else if (art.residents.Length > 0)
                    skin = art.residents[(skinIndex >= 0 ? skinIndex : nextSkin++) % art.residents.Length];
            }
            if (skin != null && skin.walk.Length < 12) skin = null;
            if (skin != null)
            {
                if (marker) marker.gameObject.SetActive(false);
                body = Part("Body", skin.walk[0], 0);
                body.transform.localScale = Vector3.one * skin.scale;
            }
            mask = Mask(agent.Angle, out sector);
            cone = Part("Sight", sector, -800);
            cone.transform.localScale = Vector3.one * agent.Range;
            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1);
            float head = skin != null ? 1.7f * skin.scale : .45f;
            track = Part("Suspicion background", pixel, 3000);
            track.color = new Color(0, 0, 0, .35f);
            track.transform.localPosition = Vector3.up * head;
            gauge = Part("Suspicion", pixel, 3001);
            BuildIcons(head);
        }

        // ---- 머리 위 표시 (프로토타입 규칙) ----
        // 주민: 의심이 있으면 게이지, 행동 중인 나대용을 보고 있으면 그 위에 ?(60 넘으면 !).
        //       목격 후 신고하러 가는 동안은 게이지 없이 ! 와 정의로까지 빨간 점선.
        // 정의로: 머리 위 경광등이 깜빡이고, 의심이 있으면 그 위에 게이지.
        static Sprite alertIcon, questionIcon, beaconRed, beaconBlue;
        static Material dashMaterial;
        static NpcDirector director;
        SpriteRenderer icon, beacon;
        LineRenderer reportLine;
        Sprite shownIcon;
        float iconSince;

        // 16×16 글자 모양. # = 글자 픽셀.
        static readonly string[] AlertGlyph = {
            "", "", "",
            "       ##       ", "       ##       ", "       ##       ", "       ##       ",
            "       ##       ", "       ##       ", "       ##       ", "",
            "       ##       ", "       ##       "
        };

        static readonly string[] QuestionGlyph = {
            "", "", "",
            "      ####      ", "     ##  ##     ", "         ##     ", "        ##      ",
            "       ##       ", "       ##       ", "", "",
            "       ##       ", "       ##       "
        };

        static readonly Color Outline = new Color(.11f, .15f, .29f);

        static bool At(string[] glyph, int x, int y) =>
            glyph != null && y < glyph.Length && x < glyph[y].Length && glyph[y][x] == '#';

        // 바나나 껍질처럼 코드 픽셀로 그린다. 남색 테두리 원(또는 둥근 네모) 안에 글자를 찍는다.
        static Sprite PixelSprite(bool round, Color fill, string[] glyph, Color mark)
        {
            const int n = 16;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x + .5f - n / 2f, dy = y + .5f - n / 2f;
                // 둥근 네모는 모서리 2px만 깎는다.
                float corner = Mathf.Max(0, Mathf.Abs(dx) - 5) + Mathf.Max(0, Mathf.Abs(dy) - 5);
                float edge = round ? Mathf.Sqrt(dx * dx + dy * dy) : Mathf.Max(Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)), corner + 5);
                int row = n - 1 - y; // 문자열은 위에서부터
                Color c = edge > 8 ? Color.clear : edge > 6.9f ? Outline : fill;
                if (c == fill && At(glyph, x, row)) c = mark;
                // 경광등 왼쪽 위 흰 반사광
                if (!round && c == fill && x >= 2 && x <= 4 && row >= 3 && row <= 7) c = Color.white;
                texture.SetPixel(x, y, c);
            }
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, n, n), Vector2.one * .5f, n, 0, SpriteMeshType.FullRect);
        }

        static void BuildArt()
        {
            if (alertIcon) return;
            var red = new Color(.97f, .28f, .35f);
            alertIcon = PixelSprite(true, red, AlertGlyph, Color.white);
            questionIcon = PixelSprite(true, new Color(1f, .82f, .2f), QuestionGlyph, Outline);
            beaconRed = PixelSprite(false, red, null, Color.white);
            beaconBlue = PixelSprite(false, new Color(.27f, .5f, 1f), null, Color.white);
        }

        // 점선: 9px 칠하고 7px 비운다(프로토타입 스크린샷 기준). 셰이더는 스프라이트와 같은 것(렌더 파이프라인 기본)을 쓴다.
        const int DashCells = 16;
        static readonly float DashLength = NpcTuning.Px(16);

        static Material DashMaterial(Material sprite)
        {
            if (dashMaterial) return dashMaterial;
            var dash = new Texture2D(DashCells, 1, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            for (int x = 0; x < DashCells; x++) dash.SetPixel(x, 0, x < 9 ? Color.white : Color.clear);
            dash.Apply(false, true);
            dashMaterial = new Material(sprite) { mainTexture = dash };
            return dashMaterial;
        }

        void BuildIcons(float head)
        {
            BuildArt();
            // 프로토타입 크기: 아이콘 28px, 경광등 30px (1유닛 = 60.33px).
            icon = Part("Status icon", alertIcon, 3010);
            icon.enabled = false;
            if (agent.IsOfficer)
            {
                beacon = Part("Beacon", beaconRed, 3010);
                beacon.transform.localPosition = Vector3.up * (head + NpcTuning.Px(4));
                beacon.transform.localScale = Vector3.one * NpcTuning.Px(30);
                // 정의로의 게이지는 경광등 위에 둔다.
                track.transform.localPosition = Vector3.up * (head + NpcTuning.Px(26));
                return;
            }
            reportLine = new GameObject("Report line").AddComponent<LineRenderer>();
            reportLine.transform.SetParent(transform, false);
            reportLine.sharedMaterial = new Material(DashMaterial(icon.sharedMaterial));
            reportLine.textureMode = LineTextureMode.Tile;
            reportLine.widthMultiplier = NpcTuning.Px(5);
            reportLine.startColor = reportLine.endColor = new Color(.91f, .27f, .24f);
            reportLine.positionCount = 2;
            reportLine.useWorldSpace = true;
            reportLine.sortingOrder = 2990;
            reportLine.enabled = false;
        }

        void UpdateIcons(PatrolBrain brain, float ratio)
        {
            if (!director) director = FindAnyObjectByType<NpcDirector>();
            if (beacon)
                beacon.sprite = Mathf.FloorToInt(Time.time * 3) % 2 == 0 ? beaconRed : beaconBlue;
            Sprite next = null;
            if (!agent.IsOfficer)
            {
                if (brain.State == NpcState.Witness) next = alertIcon;
                else if (brain.State == NpcState.Patrol && brain.SeesPlayer && ratio > .01f && director && director.Installing)
                    next = ratio > .6f ? alertIcon : questionIcon;
            }
            if (next != shownIcon)
            {
                shownIcon = next;
                iconSince = Time.time;
            }
            icon.enabled = next;
            if (next)
            {
                icon.sprite = next;
                // 나타날 때 살짝 튀어 오른다.
                float pop = 1 + .3f * Mathf.Clamp01(1 - (Time.time - iconSince) / .2f);
                // 신고하러 가는 ! 는 34px로 머리 위에 크게, 의심 ?/! 는 28px로 게이지 바로 위에.
                bool witness = brain.State == NpcState.Witness;
                icon.transform.localScale = Vector3.one * NpcTuning.Px(witness ? 34 : 28) * pop;
                float head = track.transform.localPosition.y;
                icon.transform.localPosition = Vector3.up * (head + NpcTuning.Px(witness ? 26 : 22));
            }
            if (!reportLine) return;
            var officer = director ? director.Officer : null;
            bool reporting = brain.State == NpcState.Witness && officer && officer.isActiveAndEnabled;
            reportLine.enabled = reporting;
            if (!reporting) return;
            Vector3 lift = Vector3.up * NpcTuning.Px(40);
            Vector3 from = transform.position + lift, to = officer.transform.position + lift;
            reportLine.SetPosition(0, from);
            reportLine.SetPosition(1, to);
            // 점선 간격이 화면에서 일정하도록 길이에 맞춰 반복 횟수를 정한다.
            reportLine.sharedMaterial.mainTextureScale = new Vector2(Vector3.Distance(from, to) / DashLength, 1);
        }

        void LateUpdate()
        {
            var brain = agent.Brain;
            if (brain == null) return;
            float ratio = brain.Suspicion / 100f;
            Animate(brain);
            var tint = agent.IsOfficer ? new Color(0.12f, 0.58f, 1) : Color.Lerp(Color.yellow, Color.red, ratio);
            cone.enabled = !brain.Incapacitated && brain.State != NpcState.Witness;
            cone.color = new Color(tint.r, tint.g, tint.b, brain.SeesPlayer ? .34f : 0.22f);
            if (!agent.IsOfficer && brain.SeesPlayer && ratio > 0) cone.color = new Color(1, .3f, .2f, .34f);
            cone.transform.right = brain.Facing;
            if (brain.State == NpcState.Responding || brain.Pursuing) cone.color = new Color(1f, .25f, .18f, .32f);
            // 게이지: 의심 1 초과일 때만. 신고하러 가는 주민은 ! 만 보인다. 35·70에서 노랑→주황→빨강.
            bool showGauge = brain.Suspicion > 1 && !brain.Incapacitated &&
                             (agent.IsOfficer || brain.State == NpcState.Patrol);
            gauge.enabled = track.enabled = showGauge;
            float v = brain.Suspicion;
            gauge.color = v > 70 ? new Color(.91f, .27f, .24f) : v > 35 ? new Color(.94f, .64f, .23f) : new Color(1f, .82f, .25f);
            float head = track.transform.localPosition.y;
            float width = NpcTuning.Px(36), height = NpcTuning.Px(6);
            track.transform.localScale = new Vector3(width, height, 1);
            gauge.transform.localPosition = new Vector3(width / 2 * (ratio - 1), head, 0);
            gauge.transform.localScale = new Vector3(width * ratio, height, 1);
            UpdateIcons(brain, ratio);
        }

        static Sprite Frame(Sprite[] frames, float fps, int row = 0, int columns = 0, bool once = false, float since = 0)
        {
            if (frames == null || frames.Length == 0) return null;
            if (columns <= 0) columns = frames.Length;
            int count = Mathf.Min(columns, frames.Length - row * columns);
            if (count <= 0) { row = 0; count = Mathf.Min(columns, frames.Length); }
            int step = Mathf.FloorToInt((once ? Time.time - since : Time.time) * fps);
            int index = once ? Mathf.Min(step, count - 1) : step % count;
            return frames[row * columns + index];
        }

        void Animate(PatrolBrain brain)
        {
            if (!body)
            {
                if (marker)
                    marker.localScale = brain.State == NpcState.Victim || brain.State == NpcState.Stunned
                        ? new Vector3(3.2f, 1.4f, 1) : Vector3.one * 2.5f;
                return;
            }
            Vector2 facing = brain.Facing;
            bool side = Mathf.Abs(facing.x) > Mathf.Abs(facing.y);
            int row = side ? 2 : facing.y < 0 ? 0 : 1;
            bool flip = side && facing.x < 0;
            bool moving = brain.Velocity.sqrMagnitude > 0.0004f;
            Sprite frame;
            switch (brain.State)
            {
                case NpcState.Sliding:
                    frame = Frame(skin.slip, 8);
                    break;
                case NpcState.Victim:
                case NpcState.Stunned:
                    frame = skin.stun ? skin.stun : Frame(skin.slip, 2);
                    flip = false;
                    break;
                case NpcState.Audience:
                    frame = agent.Applauding && skin.clap.Length > 0 ? Frame(skin.clap, 6) : Frame(skin.idle, 2, row, 2);
                    break;
                case NpcState.Responding:
                case NpcState.Chasing:
                    frame = skin.run.Length >= 12 ? Frame(skin.run, 11, row, 4) : Frame(skin.walk, 11, row, 4);
                    break;
                case NpcState.OnSite:
                    frame = skin.signal.Length > 0 ? Frame(skin.signal, 4) : Frame(skin.idle, 2, row, 2);
                    break;
                case NpcState.Searching:
                case NpcState.Investigating when !moving:
                    frame = skin.inspect.Length > 0 ? Frame(skin.inspect, 3) : Frame(skin.idle, 2, row, 2);
                    break;
                default:
                    if (agent.Applauding && skin.clap.Length > 0) frame = Frame(skin.clap, 6);
                    else if (moving)
                    {
                        bool hurry = brain.State == NpcState.Witness || brain.State == NpcState.Gathering;
                        frame = Frame(skin.walk, hurry ? 11 : brain.State == NpcState.Investigating ? 5 : 7, row, 4);
                    }
                    else frame = Frame(skin.idle, 2, row, 2);
                    break;
            }
            if (frame) body.sprite = frame;
            body.flipX = flip;
            body.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100);
        }

        void OnDestroy()
        {
            Destroy(pixel);
            Destroy(sector);
            Destroy(mask);
            if (reportLine) Destroy(reportLine.sharedMaterial);
        }
    }
}
