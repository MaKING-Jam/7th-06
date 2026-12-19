using System;
using UnityEngine;

namespace MakingJam.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField, Min(0)] float moveSpeed = 5f;
        [SerializeField, Min(0)] float interactionRadius = 1.5f;
        Rigidbody2D body;
        Vector2 direction;
        bool installing, inMinigame, gameLocked;

        public KeyCode BananaKey { get; set; } = KeyCode.LeftShift;
        public bool CanAct => isActiveAndEnabled && !gameLocked && !installing && !inMinigame;
        public event Action<Vector2> BananaRequested;
        public event Action<PlayerInteractionTarget> InteractionRequested;

        void Awake() => body = GetComponent<Rigidbody2D>();

        void Update()
        {
            if (!CanAct) return;
            direction = ReadDirection(Input.GetKey(KeyCode.A), Input.GetKey(KeyCode.D),
                Input.GetKey(KeyCode.S), Input.GetKey(KeyCode.W));

            if (Input.GetKeyDown(BananaKey) || (BananaKey == KeyCode.LeftShift && Input.GetKeyDown(KeyCode.RightShift)))
                RequestBanana();
            else if (Input.GetKeyDown(KeyCode.Space))
                RequestInteraction();
        }

        public static Vector2 ReadDirection(bool left, bool right, bool down, bool up)
        {
            return new Vector2((right ? 1 : 0) - (left ? 1 : 0),
                (up ? 1 : 0) - (down ? 1 : 0)).normalized;
        }

        void FixedUpdate() => body.velocity = CanAct ? direction * moveSpeed : Vector2.zero;

        public void RequestBanana()
        {
            if (CanAct) BananaRequested?.Invoke(body.position);
        }

        public void RequestInteraction()
        {
            if (!CanAct) return;
            var target = FindTarget();
            if (target) InteractionRequested?.Invoke(target);
        }

        public PlayerInteractionTarget FindTarget()
        {
            PlayerInteractionTarget nearest = null;
            float best = interactionRadius * interactionRadius;
            foreach (var hit in Physics2D.OverlapCircleAll(body.position, interactionRadius))
            {
                var target = hit.GetComponentInParent<PlayerInteractionTarget>();
                if (!target || !target.isActiveAndEnabled) continue;
                float distance = (hit.ClosestPoint(body.position) - body.position).sqrMagnitude;
                if (distance > best) continue;
                nearest = target;
                best = distance;
            }
            return nearest;
        }

        public void SetGameLocked(bool active)
        {
            gameLocked = active;
            if (active) StopMoving();
        }

        // 설치와 미니게임이 겹쳐도 두 제한이 모두 풀려야 이동한다.
        public void SetInstalling(bool active)
        {
            installing = active;
            if (active) StopMoving();
        }

        public void SetMinigame(bool active)
        {
            inMinigame = active;
            if (active) StopMoving();
        }

        void StopMoving()
        {
            direction = Vector2.zero;
            if (body) body.velocity = Vector2.zero;
        }

        void OnDisable() => StopMoving();

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, interactionRadius);
        }
    }
}
