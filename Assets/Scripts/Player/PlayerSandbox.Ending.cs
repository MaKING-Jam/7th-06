using MakingJam.Ending;
using UnityEngine;

namespace MakingJam.Player
{
    // 게임이 끝난 뒤 화면과의 연결. 일반 모드 엔딩(EndingScene)의 버튼이 씬을 다시 읽게 하고,
    // 챌린지 모드는 전용 결과 화면(ChallengeResultView)을 붙인다.
    public sealed partial class PlayerSandbox
    {
        void Awake()
        {
            gameObject.AddComponent<ChallengeResultView>().Bind(this);
            if (game && game.Ending)
                game.Ending.Bind(new EndingActions
                {
                    Home = ReturnToTitle,
                    Retry = RetryGame,
                    // 계속 나대용은 다른 진입 경로와 같이 확인창을 거친다.
                    Challenge = () => ChallengeConfirm.Show(StartChallenge),
                });
        }

        // IMGUI 화면(일시정지 메뉴 등)에 엔딩과 같은 계속 나대용 버튼 그림을 그린다. 잠겨 있으면 회색 그림.
        static bool ChallengeButton(Rect rect, bool open)
        {
            bool hover = open && rect.Contains(Event.current.mousePosition);
            string art = !open ? "btn_challenge_locked" : hover ? "btn_challenge_hover" : "btn_challenge_normal";
            var texture = MinigameTextures.Load("Ending/" + art);
            if (texture && Event.current.type == EventType.Repaint)
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
    }
}
