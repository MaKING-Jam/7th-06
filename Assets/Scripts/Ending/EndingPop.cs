using UnityEngine;

namespace MakingJam.Ending
{
    // 엔딩 그림이 켜질 때 delay초 뒤 살짝 튀어나오며 등장한다. 엔딩은 게임이 멈춘 뒤라 실제 시간으로 움직인다.
    sealed class EndingPop : MonoBehaviour
    {
        const float Duration = .32f;

        float delay, shownAt;
        bool stamp;
        Vector3 size = Vector3.one;

        public static void Attach(GameObject target, float delay, bool stamp = false)
        {
            // AddComponent 안에서 OnEnable이 먼저 불려 크기를 0으로 만들므로 원래 크기를 먼저 기억한다.
            var size = target.transform.localScale;
            var pop = target.AddComponent<EndingPop>();
            pop.delay = delay;
            pop.stamp = stamp;
            pop.size = size;
            pop.Restart();
        }

        void OnEnable() => Restart();

        void Restart()
        {
            shownAt = Time.unscaledTime;
            transform.localScale = Vector3.zero;
        }

        void Update()
        {
            if (stamp)
            {
                // 집계음이 끝나는 프레임에 착지하고 두 번 작게 튕긴다.
                float age = Time.unscaledTime - shownAt - EndingSound.TallySeconds;
                if (age < -.14f) return;
                float scale = age < 0 ? Mathf.Lerp(1.55f, .91f, Mathf.Pow(1 + age / .14f, 2)) :
                    age < .22f ? 1 - .09f * Mathf.Cos(age * 48) * (1 - age / .22f) : 1;
                transform.localScale = size * scale;
                return;
            }
            float t = (Time.unscaledTime - shownAt - delay) / Duration;
            if (t < 0) return;
            if (t >= 1)
            {
                transform.localScale = size;
                return;
            }
            // 1.15배까지 커졌다가 제자리로 돌아오는 짧은 튕김
            float bounce = 1 + .15f * Mathf.Sin(t * Mathf.PI);
            transform.localScale = size * (Mathf.SmoothStep(0, 1, t) * bounce);
        }
    }
}
