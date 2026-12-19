using UnityEngine;

namespace MakingJam.NPC
{
    [RequireComponent(typeof(NpcAgent))]
    public sealed class NpcView : MonoBehaviour
    {
        NpcAgent agent;
        SpriteRenderer cone, gauge, track;
        [Header("Optional art - first frame is idle")]
        [SerializeField] SpriteRenderer character;
        [SerializeField] Sprite[] up, down, left, right, applause;
        [SerializeField, Min(1)] float framesPerSecond = 8;
        [SerializeField, Min(0.01f)] float artScale = 1;
        Sprite original;
        Color originalTint;
        SpriteRenderer handL, handR;
        Vector2 lastPosition;
        Transform marker;
        Vector3 baseScale, baseOffset;
        Sprite sector, pixel;
        Texture2D mask;

        SpriteRenderer Part(string partName, Sprite sprite, int order)
        {
            var part = new GameObject(partName).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.sprite = sprite;
            part.sortingOrder = order;
            return part;
        }

        void Awake()
        {
            agent = GetComponent<NpcAgent>();
            lastPosition = transform.position;
            marker = character ? character.transform : transform.Find("Marker");
            if (marker == transform) marker = null;
            if (marker && !character) character = marker.GetComponent<SpriteRenderer>();
            if (character)
            {
                original = character.sprite;
                originalTint = character.color;
            }
            if (marker)
            {
                baseScale = marker.localScale;
                baseOffset = marker.localPosition;
            }
            // Fade just the outer pixel instead of magnifying a binary edge.
            const int size = 384;
            const float radius = size / 2f;
            mask = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            float half = agent.Angle * Mathf.Deg2Rad * 0.5f;
            float sine = Mathf.Sin(half), cosine = Mathf.Cos(half);
            var data = new Color32[size * size];
            for (int i = 0; i < data.Length; i++)
            {
                float x = i % size + 0.5f - radius;
                float y = i / size + 0.5f - radius;
                float arc = radius - Mathf.Sqrt(x * x + y * y);
                float side = agent.Angle >= 360 ? radius : x * sine - Mathf.Abs(y) * cosine;
                float coverage = Mathf.Clamp01(Mathf.Min(arc, side) + 0.5f);
                data[i] = new Color32(255, 255, 255, (byte)(255 * coverage));
            }
            mask.SetPixels32(data);
            mask.Apply(true, true);
            sector = Sprite.Create(mask, new Rect(0, 0, size, size), Vector2.one * 0.5f,
                size / 2f, 0, SpriteMeshType.FullRect);
            cone = Part("Sight", sector, 1);
            cone.transform.localScale = Vector3.one * agent.Range;
            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1);
            track = Part("Suspicion background", pixel, 9);
            track.color = Color.black;
            track.transform.localPosition = Vector3.up * 0.45f;
            track.transform.localScale = new Vector3(0.64f, 0.1f, 1);
            gauge = Part("Suspicion", pixel, 10);
            handL = Part("Left clap", pixel, 8);
            handR = Part("Right clap", pixel, 8);
            handL.transform.localScale = handR.transform.localScale = Vector3.one * 0.1f;
        }

        void LateUpdate()
        {
            var brain = agent.Brain;
            float ratio = brain.Suspicion / 100f;
            Animate(brain);
            var tint = agent.IsOfficer ? new Color(0.12f, 0.58f, 1) : Color.Lerp(Color.yellow, Color.red, ratio);
            cone.enabled = brain.State != NpcState.Witness && brain.State != NpcState.Victim;
            cone.color = new Color(tint.r, tint.g, tint.b, 0.27f);
            cone.transform.right = brain.Facing;
            gauge.enabled = track.enabled = ratio > 0;
            if (brain.State == NpcState.Responding || brain.Pursuing) cone.color = new Color(1f, .25f, .18f, .32f);
            gauge.color = tint;
            gauge.transform.localPosition = new Vector3(0.3f * (ratio - 1), 0.45f, 0);
            gauge.transform.localScale = new Vector3(0.6f * ratio, 0.065f, 1);
        }

        void Animate(PatrolBrain brain)
        {
            Vector2 facing = brain.Facing;
            bool walking = (brain.Position - lastPosition).sqrMagnitude > 0.0000001f;
            lastPosition = brain.Position;
            bool clapping = agent.Applauding;
            float phase = Mathf.Abs(Mathf.Sin(Time.time * 13));
            var frames = Mathf.Abs(facing.x) > Mathf.Abs(facing.y)
                ? (facing.x < 0 ? left : right) : (facing.y < 0 ? down : up);
            bool clapFrames = clapping && applause != null && applause.Length > 0;
            if (clapFrames) frames = applause;
            handL.enabled = handR.enabled = clapping && !clapFrames;
            if (handL.enabled)
            {
                float gap = 0.04f + 0.18f * phase;
                handL.transform.localPosition = new Vector3(-gap, 0.23f, 0);
                handR.transform.localPosition = new Vector3(gap, 0.23f, 0);
            }
            if (!marker || !character) return;
            Sprite frame = null;
            if (frames != null && frames.Length > 0)
            {
                int index = walking || clapping ? Mathf.FloorToInt(Time.time * framesPerSecond) % frames.Length : 0;
                frame = frames[index];
            }
            character.sprite = frame ? frame : original;
            character.color = frame ? Color.white : originalTint;
            float bob = clapping ? 0.12f * phase : walking && !frame ? 0.035f * phase : 0;
            marker.localPosition = baseOffset + Vector3.up * bob;
            var scale = frame ? Vector3.one * artScale : baseScale;
            marker.localScale = brain.State == NpcState.Victim ?
                Vector3.Scale(scale, new Vector3(1.3f, 0.55f, 1)) : scale;
        }

        void OnDestroy()
        {
            Destroy(pixel);
            Destroy(sector);
            Destroy(mask);
        }
    }
}
