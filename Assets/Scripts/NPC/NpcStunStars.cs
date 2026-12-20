using UnityEngine;

namespace MakingJam.NPC
{
    // 기절한 주민(바나나 연쇄 충돌에 부딪힌 주민) 머리 위에서 별이 빙글빙글 돈다. 프로토타입 fx/dizzy.
    public sealed class NpcStunStars : MonoBehaviour
    {
        const int Frames = 4;
        const float FrameRate = 6f, SizeRatio = .45f, SortingOrder = 3050;

        static Sprite[] sprites;

        SpriteRenderer body, stars;

        public bool Visible { get; set; }

        public void Attach(SpriteRenderer target)
        {
            body = target;
            if (!LoadSprites()) return;
            stars = new GameObject("Stun stars").AddComponent<SpriteRenderer>();
            stars.transform.SetParent(transform, false);
            stars.sortingOrder = (int)SortingOrder;
            stars.enabled = false;
        }

        // dizzy: 네 칸 가로 시트
        static bool LoadSprites()
        {
            if (sprites != null) return true;
            var texture = Resources.Load<Texture2D>("Fx/dizzy");
            if (!texture) return false;
            float width = texture.width / (float)Frames;
            sprites = new Sprite[Frames];
            for (int i = 0; i < Frames; i++)
                sprites[i] = Sprite.Create(texture, new Rect(i * width, 0, width, texture.height),
                    new Vector2(.5f, .5f), width);
            return true;
        }

        void LateUpdate()
        {
            if (!stars) return;
            stars.enabled = Visible && body;
            if (!stars.enabled) return;
            var bounds = body.bounds;
            // 누운 모습이라 높이보다 긴 쪽을 기준으로 크기를 잡는다.
            float size = Mathf.Max(bounds.size.x, bounds.size.y) * SizeRatio;
            stars.sprite = sprites[(int)(Time.time * FrameRate) % Frames];
            stars.transform.position = new Vector3(bounds.center.x, bounds.max.y + size * .1f, 0);
            stars.transform.localScale = new Vector3(size, size, 1);
        }
    }
}
