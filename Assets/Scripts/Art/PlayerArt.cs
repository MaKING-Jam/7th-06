using MakingJam.NPC;
using MakingJam.Player;
using UnityEngine;

namespace MakingJam.Art
{
    // 나대용 스프라이트. 이동·조작 코드는 건드리지 않고 Rigidbody2D 속도와 상태만 읽는다.
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerArt : MonoBehaviour
    {
        PlayerController player;
        Rigidbody2D body;
        SpriteRenderer sprite;
        NpcArtLibrary.Skin skin;
        Vector2 facing = Vector2.down;

        void Start()
        {
            player = GetComponent<PlayerController>();
            body = GetComponent<Rigidbody2D>();
            var art = NpcArtLibrary.Load();
            skin = art ? art.player : null;
            if (skin == null || skin.walk.Length < 12) { enabled = false; return; }
            // 임시 원형 표시를 숨기고 같은 자리에 캐릭터를 그린다.
            foreach (var old in GetComponentsInChildren<SpriteRenderer>(true)) old.enabled = false;
            sprite = new GameObject("Body").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(transform, false);
            sprite.transform.localPosition = Vector3.down * .2f;
            sprite.transform.localScale = Vector3.one * skin.scale;
        }

        void LateUpdate()
        {
            Vector2 velocity = body ? body.velocity : Vector2.zero;
            bool moving = velocity.sqrMagnitude > .01f;
            if (moving) facing = velocity.normalized;
            bool side = Mathf.Abs(facing.x) > Mathf.Abs(facing.y);
            int row = side ? 2 : facing.y < 0 ? 0 : 1;
            bool acting = player.CanMove && !player.CanAct;
            int frame;
            Sprite[] sheet;
            if (acting && !moving && skin.setup.Length > 0) { sheet = skin.setup; frame = Mathf.FloorToInt(Time.time * 4) % sheet.Length; }
            else if (moving) { sheet = skin.walk; frame = row * 4 + Mathf.FloorToInt(Time.time * 9) % 4; }
            else { sheet = skin.idle; frame = row * 2 + Mathf.FloorToInt(Time.time * 2) % 2; }
            if (frame < sheet.Length) sprite.sprite = sheet[frame];
            sprite.flipX = side && facing.x < 0 && sheet != skin.setup;
            sprite.sortingOrder = Mathf.RoundToInt(-sprite.transform.position.y * 100);
        }
    }
}
