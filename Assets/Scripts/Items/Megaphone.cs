using System;
using MakingJam.Core;
using MakingJam.Player;
using UnityEngine;

namespace MakingJam.Items
{
    public sealed class Megaphone : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] GameManager game;
        [SerializeField, Min(0.1f)] float radius = 4f;
        [SerializeField, Min(0)] float suspicionIncrease = 10f;
        [SerializeField, Min(0)] float cooldownSeconds = 5f;

        // NPC 담당 코드에서 발동 위치, 반경, 의심 증가량을 받는다.
        public event Action<Vector2, float, float> Used;
        public float CooldownRemaining => Mathf.Max(0f, readyAt - Time.time);
        public KeyCode CallKey { get; set; } = KeyCode.Q;
        public float Cooldown { get => cooldownSeconds; set => cooldownSeconds = Mathf.Max(0, value); }
        float readyAt;

        void OnEnable() => game.RoundStarted += OnRoundStarted;
        void OnDisable() => game.RoundStarted -= OnRoundStarted;

        void OnRoundStarted(Round round)
        {
            readyAt = 0f;
        }

        // 같은 프레임에 설치나 구출이 시작되면 해당 행동을 우선한다.
        void LateUpdate()
        {
            if (MakingJam.Player.PlayerSandbox.Paused) return;
            if (readyAt > 0 && Time.time >= readyAt)
            {
                readyAt = 0;
                if (game.State == GameState.Playing) GameAudio.Play("s18_ready_1", .3f);
            }
            if (Input.GetKeyDown(CallKey)) TryUse();
        }

        public bool TryUse()
        {
            if (!isActiveAndEnabled || game.State != GameState.Playing ||
                !player.CanAct || CooldownRemaining > 0f) return false;

            readyAt = Time.time + cooldownSeconds;
            GameAudio.Play("sfx_megaphone");
            Used?.Invoke(player.GetComponent<Rigidbody2D>().position, radius, suspicionIncrease);
            return true;
        }
    }
}
