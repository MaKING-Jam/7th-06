using MakingJam.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MakingJam.Player
{
    // Main 씬의 Ready 상태에서만 사용한다. 기존 EventSystem과 한글 글꼴을 공유한다.
    public sealed partial class OpeningScreen : MonoBehaviour
    {
        const float CutSeconds = 3.6f, Fade = .8f;
        static readonly Color Ink = new Color32(17, 17, 17, 255);
        static readonly Color Paper = new Color32(251, 247, 238, 255);
        static readonly Color Yellow = new Color32(255, 210, 63, 255);
        static readonly string[] Pictures = { "Child", "Jobless", "Idea" };
        static readonly string[] Narration = {
            "20년 전. 칭찬은 늘 <color=#2873cb>정의로</color>의 몫이었다.", "그리고 20년 뒤.", "그러던 어느 날, 좋은 생각이 떠올랐다."
        };

        GameManager game;
        Font font;
        RectTransform stage, story, menu, logo;
        CanvasGroup page;
        readonly CanvasGroup[] cuts = new CanvasGroup[3], lines = new CanvasGroup[3];
        readonly CanvasGroup[] first = new CanvasGroup[3], second = new CanvasGroup[2];
        readonly Image[] dots = new Image[3];
        Text hint;
        Sprite rounded;
        float elapsed, wheelReady;
        bool manual;
        int selected;

        // startChallenge: 홈 화면 챌린지 버튼·히든 루트가 부른다. 씬을 새로 불러 챌린지를 처음부터 시작한다.
        public static void Create(GameManager manager, Font typeface, bool showTitle = false, System.Action startChallenge = null)
        {
            var root = new GameObject("Opening & Title", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var screen = root.AddComponent<OpeningScreen>();
            screen.game = manager;
            screen.font = typeface;
            screen.startChallenge = startChallenge;
            screen.Build(showTitle);
        }

        // 중앙 1280×720 안에서 프로토타입의 좌상단 좌표를 사용한다.
        static RectTransform Place(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
            return rect;
        }

        Image Box(Transform parent, Rect r, Color color, bool soft = false)
        {
            var image = Place(parent, "Panel", r.x, r.y, r.width, r.height).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (soft)
            {
                image.sprite = rounded;
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        // title: 큰 제목 글꼴(KBO 다이아고딕)
        Text Label(Transform parent, string value, Rect r, int size, Color color, bool title = false)
        {
            var text = Place(parent, "Text", r.x, r.y, r.width, r.height).gameObject.AddComponent<Text>();
            text.font = title ? MakingJam.NPC.GameFont.Title() : font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.supportRichText = true;
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        static RectTransform Art(Transform parent, string name, Rect r)
        {
            var rect = Place(parent, name, r.x, r.y, r.width, r.height);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("Opening/" + name);
            image.raycastTarget = false;
            return rect;
        }

        // 말풍선·버튼·진행 점에 쓰는 공통 모서리.
        static Sprite Corners()
        {
            var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(16 - new Vector2(x - 15.5f, y - 15.5f).magnitude)));
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, 32, 32), Vector2.one * .5f, 100, 0,
                SpriteMeshType.FullRect, Vector4.one * 15);
        }

        void OnDestroy()
        {
            if (!rounded) return;
            Destroy(rounded.texture);
            Destroy(rounded);
        }

        void Build(bool showTitle)
        {
            rounded = Corners();
            var matte = gameObject.AddComponent<Image>();
            matte.color = Ink;
            stage = Place(transform, "Stage", 0, 0, 1280, 720);
            stage.anchorMin = stage.anchorMax = Vector2.one * .5f;
            stage.anchoredPosition = Vector2.zero;
            story = Place(stage, "Opening", 0, 0, 1280, 720);
            page = story.gameObject.AddComponent<CanvasGroup>();
            Box(story, new Rect(0, 0, 1280, 720), Paper);
            Box(story, new Rect(136, 88, 1008, 570), Ink);
            for (int i = 0; i < 3; i++)
            {
                lines[i] = Label(story, Narration[i], new Rect(60, 20, 1160, 60), 32, Ink).gameObject.AddComponent<CanvasGroup>();
                var cut = Art(story, Pictures[i], new Rect(140, 92, 1000, 562));
                cuts[i] = cut.gameObject.AddComponent<CanvasGroup>();
                dots[i] = Box(story, new Rect(22, 330 + 24 * i, 12, 12), Ink, true);
            }
            var child = cuts[0].transform;
            Tag(child, new Rect(18, 18, 116, 36), "<color=#4da6ff>정의로</color>", 21);
            Tag(child, new Rect(866, 508, 116, 36), "<color=#ff4d4d>나대용</color>", 21);
            first[0] = Bubble(child, new Rect(592, 18, 380, 70), "“<color=#2873cb>정의로</color>는 참 잘했어요!”", 26, false);
            second[0] = Bubble(child, new Rect(353, 364, 262, 66), "“<color=#d63030>나대용</color>! 또 너니?!”", 23, true);
            var adult = cuts[1].transform;
            Tag(adult, new Rect(18, 18, 320, 46), "<color=#ff4d4d>나대용</color> · 무직 백수", 25);
            first[1] = Bubble(adult, new Rect(366, 44, 410, 76), "“아… 박수 받고 싶다.”", 27, false);
            second[1] = Tag(adult, new Rect(590, 492, 390, 52), "<color=#2873cb>정의로</color>는 순경이 됐다는데…", 24, true)
                .gameObject.AddComponent<CanvasGroup>();
            first[2] = Bubble(cuts[2].transform, new Rect(150, 450, 700, 90), "“사고가 없으면… 만들면 되잖아?”", 34, true);
            hint = Label(story, "", new Rect(900, 679, 370, 36), 18, new Color32(85, 85, 85, 255));
            menu = Place(stage, "Title", 0, 0, 1280, 720);
            Art(menu, "Cover", new Rect(0, 0, 1280, 720));
            // 문서용 로고의 투명 여백만 제외하고 그림 비율을 유지한다.
            logo = Art(menu, "Logo", new Rect(371, 4, 538, 538f * 660 / 1600));
            logo.GetComponent<RawImage>().uvRect = new Rect(112f / 1774, 97f / 887, 1600f / 1774, 660f / 887);
            logo.pivot = new Vector2(.5f, 0);
            var shadow = logo.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(0, -8);
            shadow.effectColor = new Color(0, 0, 0, .25f);
            // 일반 모드 S급을 한 번이라도 달성했으면 챌린지 버튼을 함께 놓는다(히든 루트 진입은 해금하지 않음).
            if (GameRecords.ChallengeUnlocked && startChallenge != null)
            {
                MenuButton("게임 시작", new Rect(298, 596, 216, 62), Yellow, StartPlay);
                MenuButton("게임 방법", new Rect(532, 596, 216, 62), Paper, OpenGuide);
                MenuButton(ChallengeMode.DisplayName, new Rect(766, 596, 216, 62), Coral, StartChallengeFromMenu);
            }
            else
            {
                MenuButton("게임 시작", new Rect(415, 596, 216, 62), Yellow, StartPlay);
                MenuButton("게임 방법", new Rect(649, 596, 216, 62), Paper, OpenGuide);
            }
            MenuButton("오프닝 다시 보기", new Rect(547, 668, 186, 32), Paper, Replay);
            if (showTitle) ShowTitle();
            else Replay();
        }

        Image Tag(Transform parent, Rect r, string value, int size, bool light = false)
        {
            var panel = Box(parent, r, light ? Paper : Ink, true);
            Label(panel.transform, value, new Rect(0, 0, r.width, r.height), size, light ? Ink : Yellow);
            return panel;
        }

        CanvasGroup Bubble(Transform parent, Rect r, string value, int size, bool right)
        {
            var panel = Box(parent, r, Ink, true);
            float x = right ? r.width - 60 : 40;
            Box(panel.transform, new Rect(x, r.height - 16, 24, 24), Ink).rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            Box(panel.transform, new Rect(x + 3, r.height - 19, 18, 18), Color.white).rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            Box(panel.transform, new Rect(4, 4, r.width - 8, r.height - 8), Color.white, true);
            Label(panel.transform, value, new Rect(0, 0, r.width, r.height), size, Ink);
            return panel.gameObject.AddComponent<CanvasGroup>();
        }

        void MenuButton(string title, Rect r, Color color, UnityEngine.Events.UnityAction action)
        {
            bool small = r.height < 40;
            if (!small) Box(menu, new Rect(r.x + 5, r.y + 5, r.width, r.height), Ink, true);
            var edge = Box(menu, r, Ink, true);
            edge.name = title;
            var face = Box(edge.transform, new Rect(3, 3, r.width - 6, r.height - 6), color, true);
            face.raycastTarget = true;
            Label(edge.transform, title, new Rect(0, 0, r.width, r.height), small ? 17 : 30, action == null ? new Color32(77, 77, 82, 255) : Ink);
            var button = edge.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            var colors = button.colors;
            colors.disabledColor = new Color32(213, 214, 220, 255);
            button.colors = colors;
            button.interactable = action != null;
            if (action != null) button.onClick.AddListener(() =>
            {
                // 클릭한 버튼이 선택된 채 남으면 Space(박수)가 그 버튼을 다시 누른다.
                if (UnityEngine.EventSystems.EventSystem.current)
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                MakingJam.Core.GameAudio.Play("s52_button_1");
                action();
            });
        }

        void StartChallengeFromMenu()
        {
            var start = startChallenge;
            startChallenge = null;
            start?.Invoke();
        }

        void StartPlay()
        {
            game.StartGame();
            Destroy(gameObject);
        }

        void Replay()
        {
            ResetSecret();
            elapsed = wheelReady = 0;
            manual = false;
            selected = 0;
            menu.gameObject.SetActive(false);
            story.gameObject.SetActive(true);
            DrawStory();
        }

        void ShowTitle()
        {
            elapsed = 0;
            story.gameObject.SetActive(false);
            menu.gameObject.SetActive(true);
            AnimateLogo();
        }

        void Update()
        {
            if (!game || game.State != GameState.Ready)
            {
                Destroy(gameObject);
                return;
            }

            if (guide)
            {
                UpdateGuide(Mathf.Min(.05f, Time.unscaledDeltaTime));
                return;
            }

            elapsed += Mathf.Min(.05f, Time.unscaledDeltaTime);
            if (menu.gameObject.activeSelf)
            {
                AnimateLogo();
                UpdateSecret(Mathf.Min(.05f, Time.unscaledDeltaTime));
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape) || (!manual && elapsed >= CutSeconds * cuts.Length))
            {
                ShowTitle();
                return;
            }
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0 && Time.unscaledTime >= wheelReady)
            {
                wheelReady = Time.unscaledTime + .45f;
                Move(wheel > 0 ? -1 : 1, true);
            }
            else if (elapsed > .3f && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space)
                || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.DownArrow)))
                Move(1, false);
            if (story.gameObject.activeSelf) DrawStory();
        }

        void Move(int direction, bool wheel)
        {
            int current = Mathf.Min(cuts.Length - 1, (int)(elapsed / CutSeconds));
            if (wheel && !manual)
            {
                manual = true;
                selected = current;
            }
            if (direction < 0)
            {
                selected = Mathf.Max(0, selected - 1);
                elapsed = selected * CutSeconds + .6f;
                return;
            }
            if ((manual ? selected : current) >= cuts.Length - 1)
            {
                ShowTitle();
                return;
            }
            selected = (manual ? selected : current) + 1;
            float end = selected * CutSeconds;
            elapsed = elapsed < end - Fade ? end - Fade : end;
        }

        void DrawStory()
        {
            if (manual) elapsed = Mathf.Min(elapsed, (selected + 1) * CutSeconds - Fade);
            int index = Mathf.Min(cuts.Length - 1, (int)(elapsed / CutSeconds));
            float local = elapsed - index * CutSeconds;
            float blend = index == cuts.Length - 1 ? 0 : Mathf.SmoothStep(0, 1, (local - CutSeconds + Fade) / Fade);
            page.alpha = Mathf.Clamp01(2 * (manual ? elapsed : Mathf.Min(elapsed, cuts.Length * CutSeconds - elapsed)));
            for (int i = 0; i < cuts.Length; i++)
            {
                bool active = i == index;
                cuts[i].alpha = active ? 1 : i == index + 1 ? blend : 0;
                lines[i].alpha = active ? 1 - blend : cuts[i].alpha;
                first[i].alpha = active ? Mathf.Clamp01((local - .4f) / .3f) : 0;
                if (i < second.Length)
                    second[i].alpha = active ? Mathf.Clamp01((local - (i == 0 ? 1 : 1.2f)) / .3f) : 0;
                dots[i].color = active ? new Color32(232, 69, 60, 255) : new Color32(207, 200, 184, 255);
            }
            hint.text = index == 2 ? "Space 또는 스크롤: 시작 화면" : "Space 또는 스크롤: 다음 컷";
        }

        static readonly AnimationCurve Drop = new AnimationCurve(
            new Keyframe(0, 1.5f), new Keyframe(.34f, 0), new Keyframe(.5f, .24f),
            new Keyframe(.66f, 0), new Keyframe(.78f, .1f), new Keyframe(.89f, 0),
            new Keyframe(.95f, .03f), new Keyframe(1, 0));
        static readonly AnimationCurve Landing = new AnimationCurve(
            new Keyframe(0, 0), new Keyframe(.28f, 0), new Keyframe(.34f, .1f), new Keyframe(.5f, 0),
            new Keyframe(.66f, .05f), new Keyframe(.78f, 0), new Keyframe(.89f, .02f), new Keyframe(1, 0));

        void AnimateLogo()
        {
            float t = Mathf.Clamp01(elapsed / 1.35f);
            float height = logo.rect.height;
            logo.anchoredPosition = new Vector2(640, -4 - height + height * Drop.Evaluate(t));
            float squash = Landing.Evaluate(t);
            logo.localScale = new Vector3(1 + squash * .7f, 1 - squash, 1);
        }
    }
}
