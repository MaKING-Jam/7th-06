using System.Collections.Generic;
using UnityEngine;

// 구출 직후의 박수 연출 (프로토타입 방식):
//  - 관객 주민 머리 위에 작은 박수 아이콘이 좌우로 살랑이며 짝짝 친다.
//  - 사고 지점에서 박수 아이콘이 위로 확 튀었다가 떨어지며 사라진다.
public sealed class ClapCheer : MonoBehaviour
{
    const int SortingOrder = 3100;
    const float FrameRate = 7f, AppearSeconds = .25f, FadeSeconds = .4f;
    const float BaseSeconds = 2.4f, SecondsPerClap = .08f;
    const int MaxBonusClaps = 20;
    // 아이콘 크기·흔들림은 주민 키에 대한 비율
    const float IconScale = .36f, SwaySpeed = 6f, Sway = .06f, Hop = .025f;
    const float BurstSeconds = 1.4f, BurstScale = .4f, Gravity = 1.7f;
    const int MinBurst = 6, MaxBurst = 40;

    sealed class Cheer
    {
        public Transform Target;
        public SpriteRenderer Body, Icon;
        public float Start, Duration, Phase, Height;
    }

    sealed class Spark
    {
        public SpriteRenderer View;
        public Vector3 Velocity;
        public float Start, Size, Height, Spin;
    }

    static ClapCheer instance;
    static Sprite[] frames;

    readonly List<Cheer> cheers = new List<Cheer>();
    readonly List<Spark> sparks = new List<Spark>();
    readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();

    // 박수 유도 창에서 많이 칠수록 오래 박수친다.
    public static float Duration(int claps) => BaseSeconds + Mathf.Min(claps, MaxBonusClaps) * SecondsPerClap;

    public static void Play(IReadOnlyList<Transform> audience, int claps, Vector3 site)
    {
        if (!LoadFrames()) return;
        if (!instance) instance = new GameObject("Clap Cheer").AddComponent<ClapCheer>();
        float duration = Duration(claps);
        float height = 0;
        foreach (var target in audience)
            if (target) height = Mathf.Max(height, instance.Add(target, duration));
        if (height <= 0) height = 1f;
        int count = Mathf.Clamp(audience.Count * 3 + claps / 2, MinBurst, MaxBurst);
        instance.Burst(site + Vector3.up * height * .6f, height, count);
    }

    // clap_motion: 두 칸(손 벌림 / 맞닿음) 시트
    static bool LoadFrames()
    {
        if (frames != null) return true;
        var texture = MinigameTextures.Load("Minigame/clap_motion");
        if (!texture) return false;
        float half = texture.width / 2f;
        var pivot = new Vector2(.5f, .5f);
        frames = new[]
        {
            Sprite.Create(texture, new Rect(0, 0, half, texture.height), pivot, texture.height),
            Sprite.Create(texture, new Rect(half, 0, half, texture.height), pivot, texture.height)
        };
        return true;
    }

    // 반환값: 주민 키 (터지는 박수 크기 기준)
    float Add(Transform target, float duration)
    {
        var body = FindBody(target);
        float height = body ? body.bounds.size.y : 1f;
        var existing = cheers.Find(c => c.Target == target);
        if (existing != null)
        {
            existing.Start = Time.time;
            existing.Duration = duration;
            return height;
        }
        cheers.Add(new Cheer
        {
            Target = target,
            Body = body,
            Icon = Rent(SortingOrder),
            Start = Time.time,
            Duration = duration,
            Phase = Random.value * 10f,
            Height = height
        });
        return height;
    }

    // 시야 부채꼴 같은 다른 파트가 아니라 주민 몸 스프라이트를 고른다.
    static SpriteRenderer FindBody(Transform target)
    {
        var named = target.Find("Body");
        if (named && named.TryGetComponent(out SpriteRenderer body)) return body;
        return target.GetComponentInChildren<SpriteRenderer>();
    }

    void Burst(Vector3 from, float height, int count)
    {
        float now = Time.time;
        for (int i = 0; i < count; i++)
        {
            var view = Rent(SortingOrder + 1);
            view.sprite = frames[Random.Range(0, 2)];
            view.transform.position = from + new Vector3(Random.Range(-.5f, .5f) * height, 0, 0);
            view.transform.localScale = Vector3.zero;
            sparks.Add(new Spark
            {
                View = view,
                Velocity = new Vector3(Random.Range(-1f, 1f) * height * 1.3f, Random.Range(1f, 2.3f) * height, 0),
                Start = now - Random.value * .08f,
                Size = height * BurstScale * Random.Range(.8f, 1.15f),
                Height = height,
                Spin = Random.Range(-90f, 90f)
            });
        }
    }

    void Update()
    {
        float now = Time.time, dt = Time.deltaTime;
        for (int i = cheers.Count - 1; i >= 0; i--)
            if (!StepCheer(cheers[i], now))
            {
                Return(cheers[i].Icon);
                cheers.RemoveAt(i);
            }
        for (int i = sparks.Count - 1; i >= 0; i--)
            if (!StepSpark(sparks[i], now, dt))
            {
                Return(sparks[i].View);
                sparks.RemoveAt(i);
            }
    }

    // 머리 위에서 좌우로 살랑이며 두 프레임을 번갈아 짝짝. 등장 때 톡 튀어나오고 끝날 때 흐려진다.
    bool StepCheer(Cheer cheer, float now)
    {
        float t = now - cheer.Start;
        if (!cheer.Target || !cheer.Target.gameObject.activeInHierarchy || t >= cheer.Duration) return false;

        float clock = t + cheer.Phase, h = cheer.Height;
        int frame = (int)(clock * FrameRate) % 2;
        float appear = MinigameSkin.EaseOutBack(Mathf.Clamp01(t / AppearSeconds));
        float fade = Mathf.Clamp01((cheer.Duration - t) / FadeSeconds);
        float size = h * IconScale * appear;
        float sway = Mathf.Cos(clock * SwaySpeed) * h * Sway;
        float hop = Mathf.Abs(Mathf.Sin(clock * 8f)) * h * Hop;

        var icon = cheer.Icon;
        icon.sprite = frames[frame];
        icon.transform.position = Head(cheer) + new Vector3(sway, h * IconScale * .55f + hop, 0);
        icon.transform.localScale = new Vector3(size, size, 1);
        icon.color = Color.white.WithAlpha(fade);
        return true;
    }

    // 위로 튀었다가 중력으로 떨어지며 흐려진다.
    static bool StepSpark(Spark spark, float now, float dt)
    {
        float t = (now - spark.Start) / BurstSeconds;
        if (t >= 1) return false;
        if (t < 0) return true;
        spark.Velocity += Vector3.down * Gravity * spark.Height * dt;
        var view = spark.View.transform;
        view.position += spark.Velocity * dt;
        view.rotation = Quaternion.Euler(0, 0, spark.Spin * t);
        view.localScale = Vector3.one * spark.Size * MinigameSkin.EaseOutBack(Mathf.Clamp01(t * 6f));
        spark.View.color = Color.white.WithAlpha(1 - t * t);
        return true;
    }

    static Vector3 Head(Cheer cheer) => cheer.Body
        ? new Vector3(cheer.Body.bounds.center.x, cheer.Body.bounds.max.y, 0)
        : cheer.Target.position + Vector3.up;

    SpriteRenderer Rent(int order)
    {
        var view = pool.Count > 0 ? pool.Pop() : new GameObject("Clap").AddComponent<SpriteRenderer>();
        view.transform.SetParent(transform, false);
        view.transform.rotation = Quaternion.identity;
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
