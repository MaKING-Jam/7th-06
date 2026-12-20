using System.Collections.Generic;
using UnityEngine;

// 박수 유도 창이 닫힌 뒤, 관객 주민 머리 위에서 박수 아이콘이 짝짝 치고 작은 박수가 피어오른다.
public sealed class ClapCheer : MonoBehaviour
{
    const int SortingOrder = 3100;
    const float FrameRate = 7f, AppearSeconds = .25f, FadeSeconds = .4f;
    const float PuffSeconds = .9f, BaseSeconds = 2.4f, SecondsPerClap = .08f;
    const int MaxBonusClaps = 20;

    sealed class Cheer
    {
        public Transform Target;
        public SpriteRenderer Body, Icon;
        public float Start, Duration, NextPuff, Phase, Size;
    }

    sealed class Puff
    {
        public SpriteRenderer View;
        public Vector3 From;
        public float Start, Drift;
    }

    static ClapCheer instance;
    static Sprite[] frames;

    readonly List<Cheer> cheers = new List<Cheer>();
    readonly List<Puff> puffs = new List<Puff>();
    readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();

    // claps: 박수 유도 창에서 친 횟수. 많이 칠수록 오래 박수친다.
    public static void Play(IEnumerable<Transform> audience, int claps)
    {
        if (!LoadFrames()) return;
        if (!instance) instance = new GameObject("Clap Cheer").AddComponent<ClapCheer>();
        float duration = BaseSeconds + Mathf.Min(claps, MaxBonusClaps) * SecondsPerClap;
        foreach (var target in audience)
            if (target) instance.Add(target, duration);
    }

    // clap_motion: 두 칸(손 벌림 / 맞닿음) 시트
    static bool LoadFrames()
    {
        if (frames != null) return true;
        var texture = MinigameTextures.Load("Minigame/clap_motion");
        if (!texture) return false;
        float half = texture.width / 2f;
        var pivot = new Vector2(.5f, 0);
        frames = new[]
        {
            Sprite.Create(texture, new Rect(0, 0, half, texture.height), pivot, texture.height),
            Sprite.Create(texture, new Rect(half, 0, half, texture.height), pivot, texture.height)
        };
        return true;
    }

    void Add(Transform target, float duration)
    {
        var existing = cheers.Find(c => c.Target == target);
        if (existing != null)
        {
            existing.Start = Time.time;
            existing.Duration = duration;
            return;
        }
        var body = target.GetComponentInChildren<SpriteRenderer>();
        float height = body ? body.bounds.size.y : 1f;
        cheers.Add(new Cheer
        {
            Target = target,
            Body = body,
            Icon = Rent(SortingOrder),
            Start = Time.time,
            Duration = duration,
            Phase = Random.value,
            Size = Mathf.Clamp(height * .42f, .25f, 1.2f),
            NextPuff = Time.time + Random.Range(.1f, .4f)
        });
    }

    void Update()
    {
        float now = Time.time;
        for (int i = cheers.Count - 1; i >= 0; i--)
            if (!StepCheer(cheers[i], now))
            {
                Return(cheers[i].Icon);
                cheers.RemoveAt(i);
            }
        for (int i = puffs.Count - 1; i >= 0; i--)
            if (!StepPuff(puffs[i], now))
            {
                Return(puffs[i].View);
                puffs.RemoveAt(i);
            }
    }

    // 머리 위에서 두 프레임을 번갈아 짝짝. 등장 때 톡 튀어나오고 끝날 때 흐려진다.
    bool StepCheer(Cheer cheer, float now)
    {
        float t = now - cheer.Start;
        if (!cheer.Target || !cheer.Target.gameObject.activeInHierarchy || t >= cheer.Duration) return false;

        float beat = (t + cheer.Phase) * FrameRate;
        int frame = (int)beat % 2;
        float appear = MinigameSkin.EaseOutBack(Mathf.Clamp01(t / AppearSeconds));
        float fade = Mathf.Clamp01((cheer.Duration - t) / FadeSeconds);
        float hop = Mathf.Abs(Mathf.Sin(beat * Mathf.PI * .5f)) * cheer.Size * .12f;
        float squash = frame == 1 ? .92f : 1f;

        var icon = cheer.Icon;
        icon.sprite = frames[frame];
        icon.transform.position = Head(cheer) + Vector3.up * (cheer.Size * .1f + hop);
        icon.transform.localScale = new Vector3(cheer.Size * appear / squash, cheer.Size * appear * squash, 1);
        icon.color = Color.white.WithAlpha(fade);

        if (now >= cheer.NextPuff && fade >= 1)
        {
            cheer.NextPuff = now + Random.Range(.3f, .5f);
            SpawnPuff(icon.transform.position, cheer.Size, now);
        }
        return true;
    }

    // 작은 박수 아이콘이 위로 떠오르며 사라진다.
    void SpawnPuff(Vector3 from, float size, float now)
    {
        var view = Rent(SortingOrder - 1);
        view.sprite = frames[0];
        view.transform.localScale = Vector3.one * size * .45f;
        puffs.Add(new Puff { View = view, From = from, Start = now, Drift = Random.Range(-1f, 1f) * size * .8f });
    }

    static bool StepPuff(Puff puff, float now)
    {
        float t = (now - puff.Start) / PuffSeconds;
        if (t >= 1) return false;
        float size = puff.View.transform.localScale.y;
        puff.View.transform.position = puff.From + new Vector3(puff.Drift * t, size * 2.2f * t, 0);
        puff.View.color = Color.white.WithAlpha(1 - t);
        return true;
    }

    static Vector3 Head(Cheer cheer) => cheer.Body
        ? new Vector3(cheer.Body.bounds.center.x, cheer.Body.bounds.max.y, 0)
        : cheer.Target.position + Vector3.up;

    SpriteRenderer Rent(int order)
    {
        var view = pool.Count > 0 ? pool.Pop() : new GameObject("Clap").AddComponent<SpriteRenderer>();
        view.transform.SetParent(transform, false);
        view.sortingOrder = order;
        view.color = Color.white;
        view.gameObject.SetActive(true);
        return view;
    }

    void Return(SpriteRenderer view)
    {
        view.gameObject.SetActive(false);
        pool.Push(view);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
