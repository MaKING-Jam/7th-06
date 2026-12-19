using UnityEngine;

namespace MakingJam.Art
{
    // 고정 장치 시트를 TrapController 상태(기본·설치·사고)에 맞춰 바꾼다.
    public sealed class TrapArt : MonoBehaviour
    {
        [SerializeField] TrapController trap;
        [SerializeField] SpriteRenderer target;
        [Tooltip("Init, Installed, Caught 순서. 사고 칸이 둘이면 번갈아 재생한다.")]
        [SerializeField] Sprite[] frames;
        [SerializeField] bool loopIncident;

        public void Setup(TrapController owner, SpriteRenderer renderer, Sprite[] sheet, bool loop)
        {
            trap = owner;
            target = renderer;
            frames = sheet;
            loopIncident = loop;
        }

        void LateUpdate()
        {
            if (!trap || !target || frames == null || frames.Length == 0) return;
            int index = trap.currentState switch
            {
                TrapController.state.Installed => 1,
                TrapController.state.Caught => loopIncident
                    ? 2 + Mathf.FloorToInt(Time.time * 4) % Mathf.Max(1, frames.Length - 2) : 2,
                _ => 0
            };
            target.sprite = frames[Mathf.Clamp(index, 0, frames.Length - 1)];
        }
    }
}
