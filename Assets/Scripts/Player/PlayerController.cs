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

        public KeyCode BananaKey { get; set; } = KeyCode.E;
        public bool CanMove => isActiveAndEnabled && !gameLocked && !inMinigame;
        public bool CanAct => CanMove && !installing;
        public bool HasMoveInput => Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.D) ||
                                    Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.W);
        public event Action<Vector2> BananaRequested;
        public event Action<PlayerInteractionTarget> InteractionRequested;

        void Awake() => body = GetComponent<Rigidbody2D>();

        void Update()
        {
            if (!CanMove) return;
            direction = ReadDirection(Input.GetKey(KeyCode.A), Input.GetKey(KeyCode.D),
                Input.GetKey(KeyCode.S), Input.GetKey(KeyCode.W));

            if (!CanAct) return;
            if (Input.GetKeyDown(BananaKey))
                RequestBanana();
            else if (Input.GetKeyDown(KeyCode.Space))
                RequestInteraction();
        }

        public static Vector2 ReadDirection(bool left, bool right, bool down, bool up)
        {
            return new Vector2((right ? 1 : 0) - (left ? 1 : 0),
                (up ? 1 : 0) - (down ? 1 : 0)).normalized;
        }

        float nextStep;
        void FixedUpdate()
        {
            body.velocity = CanMove ? direction * moveSpeed : Vector2.zero;
            if (body.velocity.sqrMagnitude < .01f || Time.time < nextStep) return;
            nextStep = Time.time + .32f;
            MakingJam.Core.GameAudio.Play("freesound_community-wood-step-sample-1-47664", .13f);
        }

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

        // 설치 중에도 이동은 허용하고 다른 행동만 막는다.
        public void SetInstalling(bool active) => installing = active;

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
