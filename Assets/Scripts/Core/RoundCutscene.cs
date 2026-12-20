using MakingJam.NPC;
using UnityEngine;

namespace MakingJam.Core
{
    // 22:00 프로토타입의 1280×720 라운드 카드.
    public sealed class RoundCutscene : MonoBehaviour
    {
        const float Duration = 2.8f, FadeIn = .35f;
        public bool FadingIn => Active && elapsed < FadeIn;
        static readonly string[] Images = { "morning", "day", "night" };
        static readonly string[] Sounds = {
            "freesound_community-quiet-town-ambience-31063",
            "freesound_community-happy-crowd-at-interval-23485",
            "blender_abstract-crickets-395138"
        };
        static readonly string[] Titles = { "아침", "낮이 됐다", "밤이 됐다" };
        static readonly string[] Captions = {
            "한산한 아침. 몸풀기!", "주민이 10명 늘었다. 관객도 목격자도 많다", "어두워서 내 주변만 보인다"
        };

        AudioSource ambience;
        Texture2D picture;
        GUIStyle label, titleLabel;
        int index, passedScore = -1;
        GameAudio gameAudio;
        float elapsed, savedScale, savedVolume;
        public bool Active { get; private set; }

        void Awake()
        {
            gameAudio = GetComponent<GameAudio>();
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.playOnAwake = false;
        }

        // passedScore >= 0이면 지난 라운드를 박수 1,000 이상으로 통과했다는 도장을 함께 찍는다.
        public void Show(Round round, int passedScore = -1)
        {
            bool newCard = !Active || index != (int)round;
            index = (int)round;
            this.passedScore = passedScore;
            if (newCard)
            {
                GameAudio.Play("s47_round_1", .18f);
                if (passedScore >= 0) GameAudio.Play("s31_judge_1", .5f);
            }
            picture = Resources.Load<Texture2D>("RoundCuts/" + Images[index]);
            ambience.clip = Resources.Load<AudioClip>("RoundCuts/" + Sounds[index]);
            ambience.volume = 0;
            if (ambience.clip) ambience.Play();
            if (!Active)
            {
                savedScale = Time.timeScale;
                savedVolume = gameAudio.MusicVolume;
            }
            Time.timeScale = 0;
            elapsed = 0;
            Active = true;
        }

        public void Tick()
        {
            elapsed += Time.unscaledDeltaTime;
            float duck = Mathf.Min(elapsed / .3f, (Duration - elapsed) / .5f);
            gameAudio.MusicVolume = savedVolume * Mathf.Lerp(1f, .4f, duck);
            ambience.volume = (index == 0 ? .385f : .224f) *
                Mathf.Clamp01(elapsed / .12f) * Mathf.Clamp01((Duration - elapsed) / .45f);
            if (elapsed >= Duration) Stop();
        }

        public void Stop()
        {
            if (!Active) return;
            Active = false;
            Time.timeScale = savedScale;
            if (gameAudio) gameAudio.MusicVolume = savedVolume;
            if (ambience) ambience.Stop();
        }

        void OnDisable() => Stop();

        void OnGUI()
        {
            if (!Active || Event.current.type != EventType.Repaint || Screen.height == 0) return;
            var matrix = GUI.matrix;
            var tint = GUI.color;
            int depth = GUI.depth;
            try
            {
                GUI.depth = -1000;
                float scale = Screen.height / 720f;
                float width = Screen.width / scale;
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
                float alpha = Mathf.Clamp01(Mathf.Min(elapsed / FadeIn, (Duration - elapsed) / .45f));
                GUI.color = new Color(1, 1, 1, alpha);
                if (picture) GUI.DrawTexture(new Rect(0, 0, width, 720), picture, ScaleMode.ScaleAndCrop);
                GUI.DrawTexture(new Rect(0, 656, width, 64), Texture2D.whiteTexture,
                    ScaleMode.StretchToFill, true, 0, new Color(.047f, .063f, .157f, .62f), 0, 0);
                label ??= new GUIStyle { font = GameFont.Get(), alignment = TextAnchor.MiddleCenter };
                titleLabel ??= new GUIStyle { font = GameFont.Title(), alignment = TextAnchor.MiddleCenter };
                DrawText(new Rect(0, 656, width, 64), Captions[index], 26, Color.white);

                float offset = 520 * Mathf.Pow(1 - Mathf.Clamp01(elapsed / .45f), 3);
                var pivot = new Vector2(index == 0 ? 470 - offset : width - 40 + offset, 56);
                GUIUtility.RotateAroundPivot(index == 0 ? 2.29f : -2.29f, pivot);
                float x = pivot.x - 430;
                GUI.DrawTexture(new Rect(x, 56, 430, 128), Texture2D.whiteTexture,
                    ScaleMode.StretchToFill, true, 0, new Color32(17, 17, 17, 255), 0, 10);
                DrawText(new Rect(x, 60, 430, 76), "ROUND 0" + (index + 1), 58, new Color32(255, 210, 63, 255), true);
                DrawText(new Rect(x, 128, 430, 52), Titles[index], 34, Color.white, true);
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
                if (passedScore >= 0) DrawPassStamp(width, alpha);
            }
            finally
            {
                GUI.matrix = matrix;
                GUI.color = tint;
                GUI.depth = depth;
            }
        }

        // "라운드 통과! 박수 1,240 / 1,000 돌파" 도장: 라운드 카드가 뜬 뒤 톡 찍힌다.
        void DrawPassStamp(float width, float alpha)
        {
            float t = Mathf.Clamp01((elapsed - .35f) / .3f);
            if (t <= 0) return;
            float pop = 1 + .6f * Mathf.Pow(1 - t, 2);
            var center = new Vector2(width / 2, 430);
            GUIUtility.ScaleAroundPivot(Vector2.one * pop, center);
            GUIUtility.RotateAroundPivot(-4f, center);
            GUI.color = new Color(1, 1, 1, alpha * t);
            var box = new Rect(center.x - 290, center.y - 70, 580, 140);
            GUI.DrawTexture(box, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                new Color32(17, 17, 17, 255), 0, 18);
            GUI.DrawTexture(new Rect(box.x + 8, box.y + 8, box.width - 16, box.height - 16), Texture2D.whiteTexture,
                ScaleMode.StretchToFill, true, 0, new Color32(255, 210, 63, 255), 0, 12);
            DrawText(new Rect(box.x, box.y + 12, box.width, 66), "라운드 통과!", 50, new Color32(17, 17, 17, 255), true);
            DrawText(new Rect(box.x, box.y + 78, box.width, 44),
                $"박수 {passedScore:N0} / 1,000 돌파", 28, new Color32(17, 17, 17, 255), true);
        }

        // title: 큰 제목 글꼴(KBO 다이아고딕)
        void DrawText(Rect area, string text, int size, Color color, bool title = false)
        {
            var style = title ? titleLabel : label;
            style.fontSize = size;
            style.normal.textColor = GameFont.ImGuiTextColor(color);
            GUI.Label(area, text, style);
        }
    }
}
