using UnityEngine;

namespace MakingJam.NPC
{
    [RequireComponent(typeof(NpcAgent))]
    public sealed class NpcView : MonoBehaviour
    {
        NpcAgent agent;
        SpriteRenderer cone, gauge, track;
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
            const int size = 128;
            mask = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float threshold = Mathf.Cos(agent.Angle * Mathf.Deg2Rad * 0.5f);
            var data = new Color32[size * size];
            for (int i = 0; i < data.Length; i++)
            {
                var p = new Vector2(i % size + 0.5f, i / size + 0.5f) / (size / 2f) - Vector2.one;
                if (p.sqrMagnitude <= 1 && p.normalized.x >= threshold) data[i] = Color.white;
            }
            mask.SetPixels32(data);
            mask.Apply(false, true);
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
        }

        void LateUpdate()
        {
            var brain = agent.Brain;
            float ratio = brain.Suspicion / 100f;
            var tint = agent.IsOfficer ? new Color(0.12f, 0.58f, 1) : Color.Lerp(Color.yellow, Color.red, ratio);
            cone.enabled = brain.State != NpcState.Witness;
            cone.color = new Color(tint.r, tint.g, tint.b, 0.27f);
            cone.transform.right = brain.Facing;
            gauge.enabled = track.enabled = ratio > 0;
            gauge.color = tint;
            gauge.transform.localPosition = new Vector3(0.3f * (ratio - 1), 0.45f, 0);
            gauge.transform.localScale = new Vector3(0.6f * ratio, 0.065f, 1);
        }

        void OnDestroy()
        {
            Destroy(pixel);
            Destroy(sector);
            Destroy(mask);
        }
    }
}
