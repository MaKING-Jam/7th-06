using System;
using MakingJam.Core;
using MakingJam.Player;
using UnityEngine;
using UnityEngine.UI;

namespace MakingJam.Ending
{
    // 엔딩 버튼이 할 일. 씬을 다시 읽는 일은 PlayerSandbox가 맡으므로 엔딩은 콜백만 안다.
    public sealed class EndingActions
    {
        public Action Home, Retry, Challenge;
    }

    // 엔딩 바 오른쪽 버튼 줄: 처음으로 · 다시 하기 · 계속 나대용.
    // 계속 나대용은 이번 엔딩이 S급일 때만 열리고, 잠겨 있으면 누를 때 짧은 안내가 뜬다.
    sealed class EndingButtons : MonoBehaviour
    {
        const float Scale = .82f, Gap = 14, RightMargin = 56, NoticeSeconds = 3f;
        static readonly Color HintGray = new Color32(150, 160, 186, 255);

        EndingActions actions;
        Image challenge;
        Sprite challengeOpen, challengeLocked;
        Button challengeButton;
        GameObject notice;
        CanvasGroup group;
        bool open;
        float noticeUntil;

        public static EndingButtons Build(RectTransform bar)
        {
            var row = bar.gameObject.AddComponent<EndingButtons>();
            row.group = bar.gameObject.AddComponent<CanvasGroup>();
            row.BuildRow(bar);
            return row;
        }

        public void Bind(EndingActions value) => actions = value;

        public void Show(bool challengeOpen)
        {
            open = challengeOpen;
            challenge.sprite = open ? this.challengeOpen : challengeLocked;
            // 잠긴 버튼은 호버 그림 없이 회색 그대로 둔다.
            challengeButton.transition = open ? Selectable.Transition.SpriteSwap : Selectable.Transition.None;
            noticeUntil = 0;
            notice.SetActive(false);
        }

        void Update()
        {
            // 진입 확인창이 떠 있는 동안에는 뒤에 있는 엔딩 버튼이 눌리지 않게 한다.
            group.interactable = group.blocksRaycasts = !ChallengeConfirm.Active;
            if (notice.activeSelf && Time.unscaledTime >= noticeUntil) notice.SetActive(false);
        }

        void BuildRow(RectTransform bar)
        {
            float x = -RightMargin;
            challengeButton = Add(bar, "btn_challenge_normal", "btn_challenge_hover", ref x, OnChallenge);
            challenge = (Image)challengeButton.targetGraphic;
            challengeOpen = challenge.sprite;
            challengeLocked = EndingArt.Get("btn_challenge_locked");
            Add(bar, "btn_restart_normal", "btn_restart_hover", ref x, () => actions?.Retry?.Invoke());
            Add(bar, "btn_home_normal", "btn_home_hover", ref x, () => actions?.Home?.Invoke());
            BuildNotice(challenge.rectTransform);
        }

        // 오른쪽 끝에서 왼쪽으로 하나씩 붙인다.
        static Button Add(RectTransform bar, string normal, string hover, ref float x, Action click)
        {
            var button = EndingUi.SpriteButton(bar, normal, hover, Scale);
            var rect = button.GetComponent<RectTransform>();
            EndingUi.Place(rect, new Vector2(1, .5f), new Vector2(x, 4), rect.sizeDelta);
            x -= rect.sizeDelta.x + Gap;
            button.onClick.AddListener(() =>
            {
                GameAudio.Play("s52_button_1");
                click();
            });
            return button;
        }

        void BuildNotice(RectTransform anchor)
        {
            var tag = EndingUi.Picture(anchor, "black_tag_blank", .8f);
            notice = tag.gameObject;
            EndingUi.Place(tag.rectTransform, new Vector2(.5f, 1), new Vector2(0, tag.rectTransform.sizeDelta.y + 30),
                tag.rectTransform.sizeDelta);
            var text = EndingUi.Label(tag.transform, "Notice", 26, EndingUi.Sun, true, TextAnchor.MiddleCenter);
            text.text = ChallengeMode.LockedNotice;
            var rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            // 안내 밑, 버튼과의 틈에 숨은 길을 은근히 알려 주는 회색 한 줄
            var hint = EndingUi.Label(tag.transform, "Hidden Hint", 19, HintGray, false, TextAnchor.MiddleCenter);
            hint.text = ChallengeMode.HiddenHint;
            EndingUi.Place(hint.rectTransform, new Vector2(.5f, 0), new Vector2(0, -26), new Vector2(360, 24));
            notice.SetActive(false);
        }

        void OnChallenge()
        {
            if (open)
            {
                actions?.Challenge?.Invoke();
                return;
            }
            GameAudio.Play("s53_notify_1", .3f);
            noticeUntil = Time.unscaledTime + NoticeSeconds;
            notice.SetActive(true);
        }
    }
}
