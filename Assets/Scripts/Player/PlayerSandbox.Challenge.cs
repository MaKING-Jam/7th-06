using MakingJam.Core;
using UnityEngine;
using C = MinigameColors;
using S = MinigameSkin;

namespace MakingJam.Player
{
    // 일반 모드 엔딩 화면의 챌린지 모드 버튼. 이번 엔딩이 S급일 때만 열리고,
    // A·B급과 실패 엔딩에서는 예전에 S급을 달성했더라도 잠근다.
    public sealed partial class PlayerSandbox
    {
        const float LockedNoticeSeconds = 2f;
        static Texture2D lockIcon;
        float lockedNoticeUntil;

        void Awake() => gameObject.AddComponent<ChallengeResultView>().Bind(this);

        void DrawChallengeButton(Vector2 center)
        {
            bool open = game.Rank == EndingRank.S;
            var rect = new Rect(center.x - 67, center.y + 42, 134, 44);
            if (ChallengeButton(rect, open))
            {
                if (open) ChallengeConfirm.Show(StartChallenge);
                else
                {
                    GameAudio.Play("s53_notify_1", .3f);
                    lockedNoticeUntil = Time.unscaledTime + LockedNoticeSeconds;
                }
            }
            if (Time.unscaledTime < lockedNoticeUntil)
            {
                var note = new Rect(center.x - 150, rect.yMax + 10, 300, 32);
                S.Round(note, C.Navy);
                S.Label(note, "S급을 달성하면 열려요!", 16, C.Cream);
            }
        }

        static bool ChallengeButton(Rect rect, bool open)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            bool pressed = hover && Input.GetMouseButton(0);
            var faceRect = rect;
            if (hover && !pressed) faceRect.y -= 2;
            var face = !open ? C.Track : hover ? C.Mint : C.Coral;
            S.Key(faceRect, "", face, pressed);
            var top = new Rect(faceRect.x, faceRect.y + (pressed ? 4 : 0), faceRect.width, faceRect.height - 6);
            if (open) S.Label(top, ChallengeMode.DisplayName, 17, C.Cream, TextAnchor.MiddleCenter, true, true);
            else
            {
                if (!lockIcon) lockIcon = MinigameTextures.Load("Challenge/lock");
                // 자물쇠 그림이 없으면 글자만 보인다.
                float textX = lockIcon ? top.x + 24 : top.x;
                if (lockIcon && S.Repaint) S.Picture(lockIcon, new Vector2(top.x + 22, top.center.y), 22);
                S.Label(new Rect(textX, top.y, top.width - (textX - top.x), top.height),
                    ChallengeMode.DisplayName, 15, C.Muted, TextAnchor.MiddleCenter, false, true);
            }
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
    }
}
