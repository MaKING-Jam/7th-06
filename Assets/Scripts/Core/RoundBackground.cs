using UnityEngine;

namespace MakingJam.Core
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class RoundBackground : MonoBehaviour
    {
        [SerializeField] GameManager game;
        [SerializeField] Sprite morning;
        [SerializeField] Sprite afternoon;
        [SerializeField] Sprite night;
        SpriteRenderer map;

        void OnEnable()
        {
            map = GetComponent<SpriteRenderer>();
            game.TimeOfDayChanged += Show;
            Show(game.CurrentRound);
        }

        void OnDisable()
        {
            if (game) game.TimeOfDayChanged -= Show;
        }

        void Show(Round round)
        {
            var sprite = round == Round.Night ? night : round == Round.Afternoon ? afternoon : morning;
            if (!sprite) return;
            map.sprite = sprite;
            // 원본 비율이 3:1에서 조금 벗어나도 기존 맵 경계와 충돌 위치를 유지한다.
            var size = sprite.bounds.size;
            transform.localScale = new Vector3(36f / size.x, 12f / size.y, 1);
        }
    }
}
