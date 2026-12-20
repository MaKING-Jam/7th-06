using System;
using MakingJam.Core;
using UnityEngine;
using C = MinigameColors;
using S = MinigameSkin;

namespace MakingJam.Player
{
    // 챌린지 모드 진입 확인창. 홈 화면 히든 루트·홈 버튼·S급 엔딩 버튼이 모두 이 창을 거친다.
    // Enter = 들어가기, Esc = 취소. 홈 화면 박수 키(Space)로는 고르지 않아 연타하다 실수로 들어가지 않는다.
    public sealed class ChallengeConfirm : MonoBehaviour
    {
        const float InputDelay = .25f;
        static ChallengeConfirm current;

        Action onEnter, onCancel;
        float openedAt;

        public static bool Active => current;

        public static void Show(Action enter, Action cancel = null)
        {
            if (current) return;
            current = new GameObject("Challenge Confirm").AddComponent<ChallengeConfirm>();
            current.onEnter = enter;
            current.onCancel = cancel;
            current.openedAt = Time.unscaledTime;
            GameAudio.Play("s53_notify_1", .3f);
        }

        void Update()
        {
            if (Time.unscaledTime - openedAt < InputDelay) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Choose(true);
            else if (Input.GetKeyDown(KeyCode.Escape)) Choose(false);
        }

        void Choose(bool enter)
        {
            GameAudio.Play("s52_button_1");
            var action = enter ? onEnter : onCancel;
            current = null;
            Destroy(gameObject);
            action?.Invoke();
        }

        void OnDestroy()
        {
            if (current == this) current = null;
        }

        void OnGUI()
        {
            if (Screen.height <= 0) return;
            int depth = GUI.depth;
            GUI.depth = -100;
            S.Begin();
            try
            {
                float pop = Mathf.Clamp01((Time.unscaledTime - openedAt) / .25f);
                var card = S.Board(ChallengeMode.ConfirmTitle, ChallengeMode.ConfirmSubtitle, pop);
                S.Label(new Rect(card.x, card.y + 74, card.width, 44), ChallengeMode.ConfirmRules, 26, C.Ink,
                    TextAnchor.MiddleCenter, false, true);
                int best = GameRecords.ChallengeBest;
                if (best > 0)
                    S.Label(new Rect(card.x, card.y + 122, card.width, 28), $"개인 최고 박수 {best:N0}", 17, C.Muted);
                bool ready = Time.unscaledTime - openedAt >= InputDelay;
                var enter = new Rect(card.center.x - 186, card.yMax - 110, 172, 60);
                var cancel = new Rect(card.center.x + 14, card.yMax - 110, 172, 60);
                if (Choice(enter, ChallengeMode.EnterLabel, C.Gold) && ready) Choose(true);
                else if (Choice(cancel, ChallengeMode.CancelLabel, C.Cream) && ready) Choose(false);
                S.Label(new Rect(enter.x, enter.yMax + 4, enter.width, 22), "Enter", 13, C.Muted);
                S.Label(new Rect(cancel.x, cancel.yMax + 4, cancel.width, 22), "Esc", 13, C.Muted);
            }
            finally
            {
                S.End();
                GUI.depth = depth;
            }
        }

        static bool Choice(Rect rect, string label, Color face)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            bool pressed = hover && Input.GetMouseButton(0);
            var faceRect = rect;
            if (hover && !pressed) faceRect.y -= 2;
            S.Key(faceRect, label, hover ? C.Mint : face, pressed, 24);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
    }
}
