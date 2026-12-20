using MakingJam.NPC;
using UnityEngine;
using UnityEngine.UI;

namespace MakingJam.Player
{
    public sealed partial class OpeningScreen
    {
        static readonly Color Navy = new Color32(26, 42, 78, 255);
        static readonly Color Red = new Color32(209, 55, 48, 255);
        static readonly Color Gray = new Color32(212, 206, 192, 255);
        static readonly Color Success = new Color32(32, 128, 78, 255);
        static readonly string[] SuccessMessages = {
            "좋아요!", "다섯 단계 완료!", "바나나 설치 성공!", "짝짝짝! 좋아요!",
            "증거 정리 완료!", "네 방향 이동 성공!", "주민 호출 성공!", "준비 완료!"
        };
        static Sprite arrowSprite;
        static readonly string[] Titles = {
            "나대용이 (자작)영웅이 되도록 도와주세요!",
            "사고 하나로 박수 받는 법", "아무도 안 볼 때 사고를 연출해요!",
            "구출할 땐 모두가 보도록!", "영웅도 뒷정리는 깔끔하게!",
            "주민의 눈을 피해요!", "다음엔 다른 사고를 연출해요!", "아침부터 밤까지, 세 라운드!"
        };

        RectTransform guide, meter, pointer;
        readonly Image[] steps = new Image[5], keys = new Image[4], taps = new Image[5];
        Image inputFrame;
        float errorUntil;
        Text instruction;
        CanvasGroup after;
        Text feedback;
        int sheet, presses, moves;
        float progress, advanceAt;
        bool waitRelease;
        Color accent;

        // 오프닝의 말풍선과 검은 명판에 쓰는 인물색을 배경에 맞춰 사용한다.
        static string GuideKeywords(string text, bool dark = false)
        {
            return text
                .Replace("정의로", dark ? "<color=#4da6ff>정의로</color>" : "<color=#2873cb>정의로</color>")
                .Replace("나대용", dark ? "<color=#ff4d4d>나대용</color>" : "<color=#d63030>나대용</color>")
                .Replace("사고", dark ? "<color=#ff994d>사고</color>" : "<color=#b94c08>사고</color>");
        }

        void OpenGuide()
        {
            ResetSecret();
            menu.gameObject.SetActive(false);
            ShowSheet(1);
        }

        void CloseGuide()
        {
            Destroy(guide.gameObject);
            MakingJam.Core.GameAudio.Play("s52_button_1");
            guide = null;
            menu.gameObject.SetActive(true);
        }

        void ShowSheet(int number)
        {
            if (guide)
            {
                MakingJam.Core.GameAudio.Play("s52_button_1");
                Destroy(guide.gameObject);
            }
            guide = Place(stage, "Guide " + number, 0, 0, 1280, 720);
            sheet = number;
            presses = moves = 0;
            errorUntil = 0;
            progress = advanceAt = 0;
            after = null;
            meter = null;
            waitRelease = Input.GetKey(KeyCode.Space);
            accent = sheet == 5 ? NpcTeamBridge.BarMint : sheet == 3 ? NpcTeamBridge.BarGold :
                sheet == 4 ? new Color32(255, 137, 110, 255) : new Color32(111, 193, 249, 255);

            Box(guide, new Rect(0, 0, 1280, 720), Paper);
            Label(guide, GuideKeywords(Titles[sheet - 1]), new Rect(145, 13, 990, 56), 35, Ink, true);
            Label(guide, "ESC  닫기", new Rect(1110, 20, 150, 38), 19, Navy);
            if (number > 1) Label(guide, "Backspace  이전 페이지", new Rect(34, 662, 260, 40), 17, Navy);
            for (int i = 1; i <= 8; i++)
                Box(guide, new Rect(20, 250 + i * 25, 13, 13), i == sheet ? Red : Gray, true);

            switch (sheet)
            {
                case 1:
                    Panel("Goal", null, 430, "박수 1,000번",
                        "매 라운드 3분 안에 박수 1,000번!\n몰래 사고를 연출하고 직접 구출해요.\n관객이 많을수록 박수도 커져요.\n<color=#ffd23f>정의로에게 세 번 들키면 끝!</color>\n세 라운드 동안 조심하세요.",
                        "SPACE", "다음");
                    break;
                case 2: BuildFlow(); break;
                case 3:
                    Panel("Setup", "Placed", 550, "바나나는 어디든!",
                        "원하는 자리에 서서 E를 꾹 눌러요.\n고양이, 사다리, 풍선은\n정해진 곳에서 Space를 꾹 눌러요.\n<color=#ffd23f>주민이 등을 돌린 순간이 기회!</color>\n시야가 닿지 않는 사각지대를 노려요.",
                        "E", "꾹 눌러 바나나 설치하기");
                    break;
                case 4:
                    Panel("Solo", "Crowd", 550, "정의로 근처에선 최대 2배!",
                        "주민 곁에서 Space로 구출을 시작해요.\n정의로가 먼저 구하면 박수도 그의 몫!\n<color=#ffd23f>바나나는 노란 칸에서 Space!</color>\n바로 점수가 정해져요.\n다른 구출 후엔 2초간 Space를 연타해요.\n10번 누르면 박수 보너스가 최대 50%!",
                        "SPACE", "연습으로 5번 연타하기");
                    break;
                case 5:
                    Panel("Evidence", "Clean", 334, "증거 옆에서 꾹!",
                        "사고가 난 곳 주변을 살펴보세요.\n증거 옆에서 사라질 때까지\nSpace를 꾹 누르세요.\n<color=#74e9a3>정의로가 먼저 찾으면 들킴 1회!</color>\n치울 때도 주민의 시선을 피해요.",
                        "SPACE", "꾹 눌러 증거 치우기");
                    break;
                case 6:
                    Panel("Caught", null, 329, "세 번 들키면 끝!",
                        "사고를 꾸미거나 증거를 치울 때\n주민이 보면 의심이 쌓여요.\n20%부터 멈춰서 나대용을 지켜봐요.\n<color=#ffd23f>시야 밖으로 피하세요!</color>\n10% 이하가 되면 다시 걸어요.\n가득 차면 정의로에게 신고해요.",
                        "WASD", "네 방향을 한 번씩 누르세요");
                    break;
                case 7:
                    Panel("Quiet", "Call", 371, "이번엔 다른 사고!",
                        "같은 장치로 연달아 구출하면\n박수는 줄고 의심은 빨리 쌓여요.\nQ로 주변 주민을 사고 현장에 불러요.\n사고가 없으면 내게 모여요.\n<color=#ffd23f>주민과 근처 정의로의 의심도 올라요!</color>\n주민은 확성기만으로 신고하진 않아요.",
                        "Q", "확성기 써 보기");
                    break;
                case 8: BuildRounds(); break;
            }
        }

        // 원본에 남은 액자와 이웃 컷을 제외한 영역을 비율 그대로 확대한다.
        // 좌표는 PNG의 왼쪽 위 기준. 입력 전후에는 같은 구도를 사용한다.
        RectTransform GuideArt(string name, Rect frame, bool thumbnail = false)
        {
            var rect = Art(guide, "Guide/" + name, frame);
            var image = rect.GetComponent<RawImage>();
            float width = image.texture.width, height = image.texture.height;
            var source = new Rect(0, 0, width, height);
            switch (name)
            {
                case "Setup":
                case "Placed": source = new Rect(16, 0, 1496, 1046); break;
                case "Solo":
                case "Crowd":
                    source = new Rect(12, 0, 1504, 1083);
                    break;
                case "Evidence":
                case "Clean": source = new Rect(12, 36, 1504, 632); break;
                case "Caught": source = new Rect(6, 3, 808, 348); break;
            }
            float scale = Mathf.Min(source.width / frame.width, source.height / frame.height);
            Vector2 size = frame.size * scale;
            Vector2 origin = source.center - size * .5f;
            if (thumbnail && name == "Placed") origin.y = source.yMax - size.y;
            if (thumbnail && name == "Crowd") origin.y = 0;
            image.uvRect = new Rect(origin.x / width, 1 - (origin.y + size.y) / height,
                size.x / width, size.y / height);
            if (name == "Crowd")
            {
                if (thumbnail) Label(rect, "짝짝짝!", new Rect(4, 2, 72, 18), 13, Ink);
                else Label(rect, "와아!  우리 동네 영웅!", new Rect(13, 11, 260, 56), 24, Ink);
            }
            return rect;
        }

        void Panel(string before, string result, int height, string heading, string body, string key, string prompt)
        {
            var frame = new Rect(68, 360 - height / 2f, 764, height);
            Box(guide, new Rect(63, frame.y - 5, 774, height + 10), Ink);
            GuideArt(before, frame);
            if (result != null)
            {
                after = GuideArt(result, frame).gameObject.AddComponent<CanvasGroup>();
                after.alpha = 0;
            }
            Box(guide, new Rect(870, 100, 382, 280), Ink, true);
            Label(guide, GuideKeywords(heading, true), new Rect(878, 114, 366, 50), 30, Yellow, true);
            var copy = Label(guide, GuideKeywords(body, true), new Rect(877, 170, 368, 199), 21, Color.white);
            copy.lineSpacing = 1.3f;
            copy.resizeTextForBestFit = true;
            copy.resizeTextMinSize = 16;
            copy.resizeTextMaxSize = 21;
            feedback = Label(guide, "", new Rect(870, 381, 382, 47), 25, Success);
            inputFrame = Box(guide, new Rect(870, 428, 382, 219), Navy, true);
            Box(guide, new Rect(873, 431, 376, 213), Color.white, true);
            // 진행 바나 연타 표시가 없는 장은 세 줄만 상자 중심에 맞춘다.
            bool hasIndicator = sheet == 3 || sheet == 4 || sheet == 5;
            float keyY = hasIndicator ? 488 : 505;
            bool moveKeys = key == "WASD";
            instruction = Label(guide, moveKeys ? "이 키(또는 방향키)를 눌러 진행하세요" : "이 키를 눌러 진행하세요",
                new Rect(875, keyY - 45, 372, 34), 18, Navy);
            if (key == "SPACE") keys[0] = Keycap(979, keyY, 164, key);
            else
            {
                const int width = 66, gap = 8;
                float start = 1061 - (key.Length * (width + gap) - gap) / 2f;
                for (int i = 0; i < key.Length; i++)
                {
                    keys[i] = Keycap(start + i * (width + gap), keyY, width, key[i].ToString());
                    if (moveKeys) KeyArrow(keys[i].transform.parent, width, MoveInput.ArrowDegrees[i]);
                }
            }
            Label(guide, prompt, new Rect(875, keyY + 70, 372, 44), 22, Ink);
            if (sheet == 4)
                for (int i = 0; i < 5; i++)
                    taps[i] = Box(guide, new Rect(993 + i * 30, keyY + 121, 16, 16), Gray, true);
            if (sheet == 3 || sheet == 5)
            {
                var bar = new Rect(929, keyY + 121, 264, 16);
                Box(guide, bar, Gray, true).pixelsPerUnitMultiplier = 2;
                var fill = Box(guide, bar, accent, true);
                fill.pixelsPerUnitMultiplier = 2;
                meter = fill.rectTransform;
                meter.pivot = new Vector2(0, .5f);
                meter.anchoredPosition = new Vector2(bar.x, -bar.center.y);
                DrawHold();
            }
        }

        void DrawHold()
        {
            // 9분할 스프라이트의 양 끝은 반지름 8로 유지하고 가운데만 늘린다.
            meter.gameObject.SetActive(progress > 0);
            meter.sizeDelta = new Vector2(Mathf.Lerp(16, 264, progress), 16);
        }

        Image Keycap(float x, float y, float width, string text)
        {
            var parent = Box(guide, new Rect(x, y, width, 64), Navy, true).transform;
            var face = Box(parent, new Rect(4, 4, width - 8, 53), Color.white, true);
            Label(parent, text, new Rect(0, 0, width, 58), 25, Navy);
            return face;
        }

        // 이동 키캡 아래쪽에 작은 방향 화살표를 붙인다(방향키로도 된다는 표시). 글자는 살짝 위로 올린다.
        void KeyArrow(Transform keycap, float width, float degrees)
        {
            var letter = keycap.GetComponentInChildren<Text>();
            if (letter) letter.rectTransform.anchoredPosition += new Vector2(0, 6);
            if (!arrowSprite)
            {
                var texture = MinigameTextures.Arrow;
                arrowSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
            }
            var arrow = Box(keycap, new Rect(width / 2 - 7, 40, 14, 14), Navy);
            arrow.sprite = arrowSprite;
            arrow.rectTransform.localEulerAngles = new Vector3(0, 0, -degrees);
        }

        void ShowKey(int index, bool active)
        {
            keys[index].color = active ? accent : Color.white;
        }

        void Footer(string prompt)
        {
            inputFrame = Box(guide, new Rect(390, 593, 500, 92), Navy, true);
            Box(guide, new Rect(393, 596, 494, 86), Color.white, true);
            instruction = Label(guide, "", new Rect(0, 606, 320, 64), 23, Navy);
            instruction.alignment = TextAnchor.MiddleLeft;
            keys[0] = Keycap(0, 607, 142, "SPACE");
            FooterPrompt(prompt);
        }

        void FooterPrompt(string prompt)
        {
            if (instruction.text == prompt) return;
            instruction.text = prompt;
            const float keyWidth = 142, gap = 28;
            float left = Mathf.Round((guide.rect.width - keyWidth - gap - instruction.preferredWidth) / 2);
            ((RectTransform)keys[0].transform.parent).anchoredPosition = new Vector2(left + keyWidth / 2, -639);
            instruction.rectTransform.anchoredPosition = new Vector2(left + keyWidth + gap + 160, -638);
        }

        void Band(float x, float width, string text, Color color)
        {
            Box(guide, new Rect(x, 100, width, 44), color, true);
            Label(guide, text, new Rect(x, 100, width, 44), 22, Color.white);
        }

        void BuildFlow()
        {
            Band(70, 456, "몰래 연출하기", Navy);
            Band(542, 456, "사람들 앞에서 활약하기", Red);
            Band(1014, 220, "다시 몰래", Navy);
            string[] art = { "Placed", "Slip", "Rescue", "Crowd", "Evidence" };
            string[] names = { "연출하기", "기다리기", "구출하기", "박수 받기", "증거 치우기" };
            string[] hints = { "시선이 없을 때 연출", "주민이 다가올 때까지", "현장으로 달려가요", "바나나는 바로 정산", "증거 옆으로 이동" };
            string[] controls = { "E 또는 Space 꾹", "멀리서 대기", "Space", "그 외엔 Space 연타", "Space 꾹" };
            for (int i = 0; i < 5; i++)
            {
                int x = 70 + 236 * i;
                steps[i] = Box(guide, new Rect(x - 5, 158, 230, 318), Paper, true);
                Box(guide, new Rect(x, 163, 220, 154), Ink);
                GuideArt(art[i], new Rect(x + 4, 167, 212, 146), true);
                Label(guide, $"{i + 1}. {names[i]}", new Rect(x, 320, 220, 50), 27, Navy);
                Label(guide, hints[i], new Rect(x, 366, 220, 45), 20, Ink);
                Box(guide, new Rect(x + 6, 419, 208, 45), i == 2 || i == 3 ? Red : Navy, true);
                Label(guide, controls[i], new Rect(x, 419, 220, 45), 21, Color.white);
            }
            Box(guide, new Rect(100, 504, 1024, 6), Gray);
            meter = Box(guide, new Rect(100, 504, 1024, 6), Red).rectTransform;
            meter.pivot = new Vector2(0, .5f);
            meter.anchoredPosition = new Vector2(100, -507);
            pointer = Place(guide, "Arrow", 0, 0, 40, 40);
            for (int i = -1; i <= 1; i += 2)
                Box(pointer, new Rect(7, 16 + 7 * i, 27, 8), Red).rectTransform.localRotation = Quaternion.Euler(0, 0, 45 * i);
            Label(guide, "연출할 땐 아무도 모르게, 구출할 땐 최대한 많은 사람 앞에서!", new Rect(50, 536, 1180, 48), 25, Navy);
            Footer("꾹 눌러 1번부터 따라가기");
            DrawFlow();
        }

        void DrawFlow()
        {
            float step = progress * 5;
            int current = Mathf.Min(4, (int)step);
            for (int i = 0; i < 5; i++)
                steps[i].color = i == current ? (i == 4 ? new Color32(162, 235, 192, 255) : Yellow) : Paper;
            float x = 180 + 236 * (current + (current == 4 ? 0 : Mathf.SmoothStep(0, 1, (step - current - .55f) / .45f)));
            pointer.anchoredPosition = new Vector2(x, -507);
            meter.localScale = new Vector3((x - 100) / 1024, 1, 1);
        }

        void BuildRounds()
        {
            string[] art = { "Morning", "Day", "Night" };
            string[] names = { "아침", "낮", "밤" };
            string[] hints = { "한적할 때 마을을 둘러보고\n장치 위치를 익혀 두세요.", "주민이 많아져요.\n관객이 모일 곳을 노려요.", "어두워지면 시야가 좁아져요.\n정의로와 주민을 살피세요." };
            for (int i = 0; i < 3; i++)
            {
                int x = 68 + i * 392;
                Box(guide, new Rect(x, 100, 374, 214), Ink);
                GuideArt(art[i], new Rect(x + 4, 104, 366, 206));
                Label(guide, $"0{i + 1}   {names[i]}", new Rect(x, 326, 374, 59), 32, i == 1 ? Red : Navy, true);
                Label(guide, GuideKeywords(hints[i]), new Rect(x, 383, 374, 86), 23, Ink);
            }
            Box(guide, new Rect(68, 496, 1158, 72), Yellow, true);
            Label(guide, "매 라운드 3분 안에 박수 1,000번을 모으세요!",
                new Rect(68, 498, 1158, 34), 24, Navy, true);
            Label(guide, "새 라운드에는 장치와 확성기를 바로 쓸 수 있어요. 의심과 들킴 횟수는 그대로 이어져요.",
                new Rect(68, 532, 1158, 32), 20, Navy);
            Footer("시작 화면으로");
        }

        bool ExpectedKeyDown()
        {
            switch (sheet)
            {
                case 3: return Input.GetKeyDown(KeyCode.E);
                case 6: return MoveInput.PressedIndex() >= 0;
                case 7: return Input.GetKeyDown(KeyCode.Q);
                default: return Input.GetKeyDown(KeyCode.Space);
            }
        }

        void RegisterGuideInput(bool correct)
        {
            errorUntil = correct ? 0 : Time.unscaledTime + .45f;
        }

        void UpdateGuide(float dt)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { CloseGuide(); return; }
            if (sheet > 1 && Input.GetKeyDown(KeyCode.Backspace)) { ShowSheet(sheet - 1); return; }
            if (advanceAt > 0)
            {
                if (Time.unscaledTime < advanceAt) return;
                if (sheet == Titles.Length) CloseGuide();
                else ShowSheet(sheet + 1);
                return;
            }
            // 마우스 클릭은 키 입력이 아니므로 오입력 표시에서 제외한다.
            bool click = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);
            if (Input.anyKeyDown && !click) RegisterGuideInput(ExpectedKeyDown());
            inputFrame.color = Time.unscaledTime < errorUntil ? Red : Navy;
            if (waitRelease && Input.GetKey(KeyCode.Space) && (sheet == 2 || sheet == 5)) return;
            waitRelease = false;
            bool space = Input.GetKeyDown(KeyCode.Space);
            switch (sheet)
            {
                case 1:
                case 8:
                    if (space) progress = 1;
                    break;
                case 2:
                case 3:
                case 5:
                    bool held = Input.GetKey(sheet == 3 ? KeyCode.E : KeyCode.Space);
                    float seconds = sheet == 2 ? 6f : sheet == 3 ? 1f : NpcTuning.CleanupSeconds;
                    if (held || sheet != 2)
                        progress = Mathf.MoveTowards(progress, held ? 1 : 0, dt / seconds);
                    ShowKey(0, held);
                    if (sheet == 2)
                    {
                        DrawFlow();
                        FooterPrompt(held ? "화살표를 따라 읽으세요" :
                            progress > 0 ? "다시 꾹 눌러 이어가기" : "꾹 눌러 1번부터 따라가기");
                    }
                    else DrawHold();
                    break;
                case 4:
                    bool tapping = Input.GetKey(KeyCode.Space);
                    ShowKey(0, tapping);
                    if (space) taps[presses++].color = Red;
                    progress = presses / 5f;
                    break;
                case 6:
                    for (int i = 0; i < MoveInput.Count; i++)
                        if (MoveInput.Pressed(i))
                        {
                            ShowKey(i, true);
                            moves |= 1 << i;
                        }
                    if (moves == 15) progress = 1;
                    break;
                case 7:
                    if (Input.GetKeyDown(KeyCode.Q)) progress = 1;
                    break;
            }
            if (progress < 1) return;
            inputFrame.color = Navy;
            if (after) after.alpha = 1;
            if (sheet != 6) ShowKey(0, true);
            string message = SuccessMessages[sheet - 1];
            if (sheet == 2 || sheet == 8)
            {
                FooterPrompt(message);
                instruction.color = Success;
            }
            else feedback.text = message;
            advanceAt = Time.unscaledTime + (sheet == 1 || sheet == 8 ? .55f : sheet == 2 ? .75f : 1.05f);
        }
    }
}
