using UnityEngine;

namespace MakingJam.NPC
{
    // 주민·정의로의 웹툰 스프라이트와 시야 부채꼴, 의심 게이지를 그린다.
    [RequireComponent(typeof(NpcAgent))]
    public sealed class NpcView : MonoBehaviour
    {
        NpcAgent agent;
        SpriteRenderer cone, gauge, track, body, badge;
        [Tooltip("-1이면 생성 순서에 따라 주민 7종을 돌아가며 쓴다.")]
        [SerializeField] int skinIndex = -1;
        static int nextSkin;
        NpcArtLibrary.Skin skin;
        Transform marker;
        Sprite sector, pixel, disc;
        Texture2D mask, discTexture;
        NpcState lastState;
        float stateSince;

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
            track.color = Color.black;
            track.transform.localPosition = Vector3.up * head;
            track.transform.localScale = new Vector3(0.64f, 0.1f, 1);
            gauge = Part("Suspicion", pixel, 3001);
            if (agent.IsOfficer)
            {
                // 발밑에 빨강·파랑으로 번갈아 깜빡이는 원.
                discTexture = Mask(360, out disc);
                badge = Part("Siren ring", disc, -790);
                badge.transform.localScale = new Vector3(.62f, .26f, 1);
            }
        }

        void LateUpdate()
        {
            var brain = agent.Brain;
            if (brain == null) return;
            float ratio = brain.Suspicion / 100f;
            if (brain.State != lastState)
            {
                lastState = brain.State;
                stateSince = Time.time;
            }
            Animate(brain);
            var tint = agent.IsOfficer ? new Color(0.12f, 0.58f, 1) : Color.Lerp(Color.yellow, Color.red, ratio);
            cone.enabled = !brain.Incapacitated && brain.State != NpcState.Witness;
            cone.color = new Color(tint.r, tint.g, tint.b, brain.SeesPlayer ? .34f : 0.22f);
            if (!agent.IsOfficer && brain.SeesPlayer && ratio > 0) cone.color = new Color(1, .3f, .2f, .34f);
            cone.transform.right = brain.Facing;
            gauge.enabled = track.enabled = ratio > 0;
            if (brain.State == NpcState.Responding || brain.Pursuing) cone.color = new Color(1f, .25f, .18f, .32f);
            gauge.color = Color.Lerp(Color.yellow, Color.red, ratio);
            float head = track.transform.localPosition.y;
            gauge.transform.localPosition = new Vector3(0.3f * (ratio - 1), head, 0);
            gauge.transform.localScale = new Vector3(0.6f * ratio, 0.065f, 1);
            if (badge)
                badge.color = Mathf.Repeat(Time.time, .8f) < .4f ? new Color(1, .2f, .2f, .55f) : new Color(.2f, .45f, 1, .55f);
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
            float since = stateSince;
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
                case NpcState.Witness when Time.time - since < .8f:
                    frame = skin.witness;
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
            if (disc) Destroy(disc);
            if (discTexture) Destroy(discTexture);
        }
    }
}
