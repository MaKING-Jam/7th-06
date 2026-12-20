using MakingJam.Core;
using MakingJam.NPC;
using MakingJam.Player;
using UnityEngine;
using C = MinigameColors;
using S = MinigameSkin;

// 프로토타입의 컷인: 사고 발생 · PERFECT 구출 · 목격자 발생 · 들킴 때 웹툰 한 칸이 오른쪽에서 밀려 들어온다.
// 보이는 동안(1.5초)은 게임 시간을 멈추고 플레이어 입력을 막는다.
public sealed class CutIn : MonoBehaviour
{
    public enum Kind { Accident, Perfect, Witness, Caught }

    const float Duration = 1.5f, EnterSeconds = .25f, FadeSeconds = .2f;
    // 사고·목격 컷인은 너무 자주 끊지 않도록 간격을 둔다. PERFECT·들킴은 항상 보인다.
    const float MinorGap = 6f;

    static readonly string[] DeviceKeys = { "banana", "cat", "ladder", "balloon" };
    static readonly string[] DeviceNames = { "바나나", "고양이", "사다리", "풍선" };

    static CutIn instance;
    public static bool Active => instance && instance.showing;

    bool showing, lockedPlayer;
    float elapsed, lastMinor = -99f, savedScale = 1f;
    Kind kind;
    Texture2D picture;
    string bubble, label;
    PlayerController player;
    GameManager game;

    public static void Show(Kind kind, NpcQuest? quest = null, string caption = null)
    {
        if (!instance) instance = new GameObject("Cut In").AddComponent<CutIn>();
        instance.Begin(kind, quest, caption);
    }

    void Begin(Kind next, NpcQuest? quest, string caption)
    {
        if (!game) game = FindFirstObjectByType<GameManager>();
        if (!player) player = FindFirstObjectByType<PlayerController>();
        if (!CanShow(next)) return;

        int device = quest.HasValue ? (int)quest.Value : -1;
        picture = LoadPicture(next, device);
        bubble = Bubble(next);
        label = caption ?? Caption(next, device);
        if (next == Kind.Perfect) GameAudio.Play("s31_judge_1", .6f);
        if (next == Kind.Witness) GameAudio.Play("s41_witness_1", .6f);
        // 사고·들킴 소리는 NpcTeamBridge가 이미 낸다.

        if (!showing) Pause();
        kind = next;
        elapsed = 0;
        showing = true;
    }

    bool CanShow(Kind next)
    {
        // 게임 중이 아니거나, 라운드 컷씬처럼 이미 시간이 멈춘 상태면 띄우지 않는다.
        if (game && game.State != GameState.Playing && next != Kind.Caught) return false;
        if (!showing && Time.timeScale == 0) return false;
        bool minor = next == Kind.Accident || next == Kind.Witness;
        if (!minor) return true;
        if (showing || Time.unscaledTime - lastMinor < MinorGap) return false;
        lastMinor = Time.unscaledTime;
        return true;
    }

    static Texture2D LoadPicture(Kind kind, int device)
    {
        string key = kind switch
        {
            Kind.Accident => device >= 0 ? DeviceKeys[device] : "cat",
            Kind.Perfect => device >= 0 ? "perfect_" + DeviceKeys[device] : "perfect",
            Kind.Witness => "witness",
            _ => "caught"
        };
        return MinigameTextures.Load("CutIns/" + key) ?? MinigameTextures.Load("CutIns/perfect");
    }

    static string Bubble(Kind kind) => kind switch
    {
        Kind.Accident => "으악!!",
        Kind.Perfect => "괜찮으세요?! 제가 왔습니다!",
        Kind.Witness => "저 사람 수상해요!",
        _ => "들켰다...!"
    };

    static string Caption(Kind kind, int device) => kind switch
    {
        Kind.Accident => device >= 0 ? $"{DeviceNames[device]} 사고 발생" : "사고 발생",
        Kind.Perfect => "PERFECT RESCUE",
        Kind.Witness => "목격자 발생",
        _ => ""
    };

    void Pause()
    {
        savedScale = Time.timeScale;
        Time.timeScale = 0;
        lockedPlayer = player && player.CanMove;
        if (lockedPlayer) player.SetGameLocked(true);
    }

    void Resume()
    {
        Time.timeScale = savedScale > 0 ? savedScale : 1;
        if (lockedPlayer && player && (!game || game.State == GameState.Playing)) player.SetGameLocked(false);
        lockedPlayer = false;
    }

    void Update()
    {
        if (!showing) return;
        elapsed += Time.unscaledDeltaTime;
        if (elapsed >= Duration) Stop();
    }

    void Stop()
    {
        if (!showing) return;
        showing = false;
        Resume();
    }

    void OnDisable() => Stop();

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void OnGUI()
    {
        if (!showing || Screen.height <= 0) return;
        GUI.depth = -20;
        S.Begin();
        try
        {
            GUI.color = Color.white.WithAlpha(Mathf.Clamp01((Duration - elapsed) / FadeSeconds));
            Draw();
        }
        finally
        {
            S.End();
        }
    }

    void Draw()
    {
        if (!S.Repaint) return;
        S.Fill(new Rect(0, 0, S.Width, S.Height), C.Shade);
        float slide = (1 - S.EaseOutCubic(Mathf.Clamp01(elapsed / EnterSeconds))) * S.Width;
        var frame = new Rect(slide + 60, 92, S.Width - 120, 380);
        S.Round(new Rect(frame.x + 8, frame.y + 10, frame.width, frame.height), new Color(0, 0, 0, .25f));
        S.Round(S.Inset(frame, -6), Color.white, true);
        S.Cover(picture, frame);
        S.Round(frame, Color.clear, true);
        DrawBubble(frame);
        DrawCaption(frame);
    }

    // 말풍선: PERFECT는 왼쪽 위(대용의 대사), 나머지는 오른쪽 위
    void DrawBubble(Rect frame)
    {
        float width = Mathf.Min(460, 60 + bubble.Length * 26);
        float x = kind == Kind.Perfect ? frame.x + 26 : frame.xMax - width - 26;
        var area = new Rect(x, frame.y - 30, width, 70);
        S.Round(area, Color.white, true);
        S.Label(area, bubble, 28, C.Ink, TextAnchor.MiddleCenter, false, true);
    }

    void DrawCaption(Rect frame)
    {
        if (string.IsNullOrEmpty(label)) return;
        var tag = new Rect(frame.xMax - 400, frame.yMax - 34, 380, 54);
        bool perfect = kind == Kind.Perfect;
        S.Round(tag, new Color32(17, 17, 17, 255));
        S.Label(tag, label, 28, perfect ? C.Gold : Color.white, TextAnchor.MiddleCenter, perfect, true);
    }
}
