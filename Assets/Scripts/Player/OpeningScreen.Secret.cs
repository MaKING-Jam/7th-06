using System.Collections.Generic;
using MakingJam.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MakingJam.Player
{
    // 홈 화면 히든 루트: 시작 화면에서 Space로 박수를 14번 치면 챌린지 모드로 들어간다.
    // 카운터나 안내는 보이지 않고, 박수가 쌓일수록 로고와 화면이 조금씩 크게 반응한다.
    public sealed partial class OpeningScreen
    {
        const float ClapIconSeconds = .9f, DiscoverySeconds = 1.2f;
        static readonly Color Coral = new Color32(255, 137, 110, 255);

        sealed class ClapIcon
        {
            public RawImage View;
            public float Born;
            public Vector2 From, Velocity;
            public float Spin, Size;
        }

        readonly HomeClapCounter secret = new HomeClapCounter(ChallengeMode.HiddenClaps, ChallengeMode.HiddenClapTimeout);
        readonly List<ClapIcon> clapIcons = new List<ClapIcon>();
        readonly Stack<RawImage> idleIcons = new Stack<RawImage>();
        System.Action startChallenge;
        RectTransform secretLayer;
        Image flash;
        float kick, wobble, discoveredAt = -1;
        int iconFrame;

        // 시작 화면이 보일 때만 Update에서 부른다. 오프닝·게임 방법·플레이 중에는 불리지 않는다.
        void UpdateSecret(float dt)
        {
            float now = Time.unscaledTime;
            // 진입 확인창이 떠 있는 동안에는 박수를 세지 않는다.
            if (ChallengeConfirm.Active)
            {
                AnimateSecret(dt);
                return;
            }
            if (discoveredAt >= 0)
            {
                AnimateDiscovery(now - discoveredAt);
                if (now - discoveredAt >= DiscoverySeconds) AskChallenge();
                AnimateSecret(dt);
                return;
            }
            secret.Tick(now);
            if (secret.Count == 0) kick = 0;
            // 홈 버튼을 클릭한 뒤 선택이 남아 있으면 Space가 그 버튼을 누르므로 비운다.
            if (EventSystem.current && EventSystem.current.currentSelectedGameObject)
                EventSystem.current.SetSelectedGameObject(null);
            if (Input.GetKeyDown(KeyCode.Space))
            {
                bool found = secret.Clap(now);
                ReactToClap(secret.Count);
                if (found) Discover();
            }
            AnimateSecret(dt);
        }

        // 홈 화면을 벗어나면(오프닝 다시 보기·게임 방법) 처음부터 다시 센다.
        void ResetSecret()
        {
            secret.Reset();
            kick = wobble = 0;
            foreach (var icon in clapIcons) Recycle(icon.View);
            clapIcons.Clear();
            if (flash) flash.color = Color.clear;
            if (logo) logo.localRotation = Quaternion.identity;
        }

        void EnsureSecretLayer()
        {
            if (secretLayer) return;
            secretLayer = Place(menu, "Applause", 0, 0, 1280, 720);
            flash = Box(secretLayer, new Rect(0, 0, 1280, 720), Color.clear);
        }

        void ReactToClap(int count)
        {
            EnsureSecretLayer();
            GameAudio.Play("s33_clap_1", .45f);
            // 1~4: 작은 박수만 / 5~9: 로고가 가볍게 통통 / 10~13: 점점 크게 흔들리고 화면이 번쩍
            int icons = count >= 10 ? 3 : count >= 5 ? 2 : 1;
            float size = count >= 10 ? 74 : count >= 5 ? 62 : 52;
            for (int i = 0; i < icons; i++)
                SpawnIcon(new Vector2(640 + Random.Range(-260f, 260f), 640 + Random.Range(-30f, 30f)),
                    new Vector2(Random.Range(-60f, 60f), -Random.Range(260f, 380f) - count * 8), size);
            if (count >= 5) kick = Mathf.Max(kick, count >= 10 ? .55f + (count - 10) * .15f : .3f);
            if (count >= 10)
            {
                wobble = (count % 2 == 0 ? 1 : -1) * (2f + (count - 10) * 1.2f);
                flash.color = new Color(Yellow.r, Yellow.g, Yellow.b, .06f + (count - 10) * .04f);
            }
        }

        // 홈 버튼과 히든 루트 모두 확인창을 거친다. 취소하면 홈 화면으로 돌아가 박수를 처음부터 다시 센다.
        void AskChallenge()
        {
            if (ChallengeConfirm.Active || startChallenge == null) return;
            SetMenuInteractable(false);
            ChallengeConfirm.Show(startChallenge, CancelChallenge);
        }

        void CancelChallenge()
        {
            discoveredAt = -1;
            if (discoveryBanner) Destroy(discoveryBanner.gameObject);
            ResetSecret();
            SetMenuInteractable(true);
        }

        void SetMenuInteractable(bool on)
        {
            var group = menu.GetComponent<CanvasGroup>();
            if (!group) group = menu.gameObject.AddComponent<CanvasGroup>();
            group.interactable = on;
            group.blocksRaycasts = on;
        }

        void Discover()
        {
            discoveredAt = Time.unscaledTime;
            // 발견 연출과 확인창이 뜨는 동안에는 홈 버튼을 막는다.
            SetMenuInteractable(false);
            GameAudio.Play("vvqne-applause-383901", .5f);
            GameAudio.Play("s31_judge_1", .5f);
            kick = 1.2f;
            for (int i = 0; i < 26; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2);
                SpawnIcon(new Vector2(640, 340), new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(320f, 640f) +
                    Vector2.down * 200, Random.Range(60f, 96f));
            }
            var banner = Box(secretLayer, new Rect(330, 268, 620, 150), Ink, true);
            banner.name = "Discovery";
            Box(banner.transform, new Rect(6, 6, 608, 138), Yellow, true);
            Label(banner.transform, ChallengeMode.DiscoveryTitle, new Rect(0, 12, 620, 70), 50, Ink, true);
            Label(banner.transform, ChallengeMode.DiscoveryCaption, new Rect(0, 84, 620, 48), 28, Ink);
            discoveryBanner = banner.rectTransform;
        }

        RectTransform discoveryBanner;

        void AnimateDiscovery(float age)
        {
            if (flash) flash.color = Color.Lerp(new Color(1, 1, 1, .85f), new Color(Yellow.r, Yellow.g, Yellow.b, .18f),
                Mathf.Clamp01(age / .5f));
            if (!discoveryBanner) return;
            float t = Mathf.Clamp01(age / .35f);
            float pop = 1 + .5f * Mathf.Pow(1 - t, 3) - .08f * Mathf.Sin(t * Mathf.PI);
            discoveryBanner.localScale = Vector3.one * pop;
            discoveryBanner.localRotation = Quaternion.Euler(0, 0, -3 * (1 - t) + 1.5f);
        }

        void SpawnIcon(Vector2 from, Vector2 velocity, float size)
        {
            var view = idleIcons.Count > 0 ? idleIcons.Pop() : NewIcon();
            if (!view) return;
            iconFrame = 1 - iconFrame;
            view.uvRect = new Rect(iconFrame * .5f, 0, .5f, 1);
            view.gameObject.SetActive(true);
            view.transform.SetAsLastSibling();
            clapIcons.Add(new ClapIcon
            {
                View = view, Born = Time.unscaledTime, From = from, Velocity = velocity,
                Spin = Random.Range(-40f, 40f), Size = size
            });
        }

        RawImage NewIcon()
        {
            var texture = MinigameTextures.Load("Minigame/clap_motion");
            if (!texture) return null;
            var view = Place(secretLayer, "Clap", 0, 0, 10, 10).gameObject.AddComponent<RawImage>();
            view.texture = texture;
            view.raycastTarget = false;
            return view;
        }

        void Recycle(RawImage view)
        {
            if (!view) return;
            view.gameObject.SetActive(false);
            idleIcons.Push(view);
        }

        // 박수 아이콘이 위로 튀었다가 떨어지며 사라지고, 로고는 받은 힘만큼 통통 튄다.
        // 좌표는 1280×720 무대의 왼쪽 위 기준(아래가 +y).
        void AnimateSecret(float dt)
        {
            float now = Time.unscaledTime;
            for (int i = clapIcons.Count - 1; i >= 0; i--)
            {
                var icon = clapIcons[i];
                float age = now - icon.Born;
                if (age >= ClapIconSeconds)
                {
                    Recycle(icon.View);
                    clapIcons.RemoveAt(i);
                    continue;
                }
                var p = icon.From + icon.Velocity * age + Vector2.up * 520 * age * age;
                var rect = icon.View.rectTransform;
                rect.anchoredPosition = new Vector2(p.x, -p.y);
                float grow = Mathf.Min(1, age / .12f);
                rect.sizeDelta = Vector2.one * icon.Size * grow;
                rect.localRotation = Quaternion.Euler(0, 0, icon.Spin * age);
                icon.View.color = new Color(1, 1, 1, Mathf.Clamp01((ClapIconSeconds - age) / .3f));
            }
            if (flash && discoveredAt < 0) flash.color = new Color(flash.color.r, flash.color.g, flash.color.b,
                Mathf.MoveTowards(flash.color.a, 0, dt * .25f));
            kick = Mathf.MoveTowards(kick, 0, dt * 2.2f);
            wobble = Mathf.MoveTowards(wobble, 0, dt * 14f);
            logo.localRotation = Quaternion.Euler(0, 0, wobble * Mathf.Sin(now * 30f));
            if (kick <= 0) return;
            float hop = Mathf.Abs(Mathf.Sin(now * 18f)) * kick * 26;
            logo.anchoredPosition += Vector2.up * hop;
            logo.localScale = Vector3.Scale(logo.localScale, new Vector3(1 + kick * .06f, 1 + kick * .06f, 1));
        }
    }
}
