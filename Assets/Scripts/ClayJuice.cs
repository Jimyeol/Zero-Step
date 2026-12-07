using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A2 소프트 클레이 테마의 "손맛" 연출:
/// - 타일이 터질 때 점토 조각이 사방으로 튀고(중력·회전), 작은 먼지가 퍼진다.
/// - 0이 된 홈(slot)에 부드러운 점토 파문(SlotRipple)이 번진다.
/// - 실패 원인 타일에는 이중 스포트라이트 링(FailureSpotlight)을 띄워 실패 원인을 한눈에 짚어 준다.
/// </summary>
public sealed class ClayJuice : MonoBehaviour
{
    public static ClayJuice Instance { get; private set; }

    private const int PoolSize = 96;
    private const int RipplePoolSize = 18;
    private const int SpotlightPoolSize = 24;
    private const int SortingOrder = 160;
    private const int RippleSortingOrder = 18;
    private const int SpotlightSortingOrder = 220;

    private struct Chunk
    {
        public SpriteRenderer renderer;
        public Vector3 velocity;
        public float spin;
        public float age;
        public float life;
        public float startScale;
        public float gravity;
        public Color color;
        public bool active;
    }

    private struct Ripple
    {
        public SpriteRenderer renderer;
        public float age;
        public float life;
        public float baseScale;
        public float startMult;
        public float endMult;
        public Color color;
        public bool active;
    }

    private struct SpotlightRing
    {
        public SpriteRenderer renderer;
        public float age;
        public float duration;
        public float delay;
        public float baseScale;
        public Color color;
        public bool active;
    }

    private readonly Chunk[] chunks = new Chunk[PoolSize];
    private readonly Ripple[] ripples = new Ripple[RipplePoolSize];
    private readonly SpotlightRing[] spotlights = new SpotlightRing[SpotlightPoolSize];
    private int cursor;
    private int rippleCursor;

    public static ClayJuice Ensure(Transform parent)
    {
        if (Instance != null)
            return Instance;
        var go = new GameObject("ClayJuice");
        if (parent != null)
            go.transform.SetParent(parent, false);
        Instance = go.AddComponent<ClayJuice>();
        return Instance;
    }

    private void Awake()
    {
        Instance = this;
        Sprite tile = VisualTheme.TileSprite;
        for (int i = 0; i < PoolSize; i++)
        {
            var go = new GameObject("ClayChunk");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = tile;
            sr.sortingOrder = SortingOrder;
            sr.enabled = false;
            chunks[i] = new Chunk { renderer = sr };
        }

        Sprite ring = VisualTheme.RingSprite;
        for (int i = 0; i < RipplePoolSize; i++)
        {
            var go = new GameObject("ClaySlotRipple");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ring;
            sr.sortingOrder = RippleSortingOrder;
            sr.enabled = false;
            ripples[i] = new Ripple { renderer = sr };
        }

        for (int i = 0; i < SpotlightPoolSize; i++)
        {
            var go = new GameObject("ClayFailureRing");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ring;
            sr.sortingOrder = SpotlightSortingOrder;
            sr.enabled = false;
            spotlights[i] = new SpotlightRing { renderer = sr };
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>타일이 0이 되어 터질 때: 점토 조각이 크게 튄다.</summary>
    public void Pop(Vector3 center, Color color, float tileWorld, float power = 1f)
    {
        float intensity = GameplayFeedback.Intensity;
        if (intensity <= 0f)
            return;
        int count = Mathf.RoundToInt(Mathf.Lerp(5f, 12f, intensity) * power);
        for (int i = 0; i < count; i++)
        {
            float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.35f, 0.35f);
            float speed = tileWorld * Random.Range(2.6f, 4.6f) * power;
            Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f + 0.45f, 0f);
            Spawn(center + dir * tileWorld * 0.18f, dir * speed, color, tileWorld * Random.Range(0.16f, 0.27f), Random.Range(0.38f, 0.6f), tileWorld * 9f);
        }
        // 가벼운 먼지(종이색)
        Color dust = VisualTheme.PaperShade;
        for (int i = 0; i < 4; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            Spawn(center, dir * tileWorld * Random.Range(0.8f, 1.4f), dust, tileWorld * Random.Range(0.1f, 0.16f), 0.35f, 0f);
        }
    }

    /// <summary>숫자가 줄어들 때: 작은 부스러기 몇 개.</summary>
    public void Crumbs(Vector3 center, Color color, float tileWorld)
    {
        float intensity = GameplayFeedback.Intensity;
        if (intensity <= 0f)
            return;
        int count = intensity >= 1f ? 4 : 2;
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0.2f, Mathf.PI - 0.2f);
            Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            Spawn(center + new Vector3(0f, tileWorld * 0.2f, 0f), dir * tileWorld * Random.Range(1.4f, 2.3f), color, tileWorld * Random.Range(0.09f, 0.14f), Random.Range(0.3f, 0.42f), tileWorld * 8f);
        }
    }

    /// <summary>스테이지 클리어: 여러 색 점토 조각이 위로 크게 터진다.</summary>
    public void Confetti(Vector3 center, float tileWorld)
    {
        float intensity = GameplayFeedback.Intensity;
        if (intensity <= 0f)
            return;
        int count = Mathf.RoundToInt(Mathf.Lerp(14f, 34f, intensity));
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0.15f, Mathf.PI - 0.15f);
            Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            Color c = i % 5 == 0 ? VisualTheme.Accent : VisualTheme.ClayColorForCount(1 + i % 6);
            Spawn(center, dir * tileWorld * Random.Range(4f, 7.5f), c, tileWorld * Random.Range(0.14f, 0.26f), Random.Range(0.7f, 1.05f), tileWorld * 11f);
        }
    }

    private void Spawn(Vector3 position, Vector3 velocity, Color color, float size, float life, float gravity)
    {
        ref Chunk c = ref chunks[cursor];
        cursor = (cursor + 1) % PoolSize;
        if (c.renderer == null)
            return;
        Sprite sprite = c.renderer.sprite;
        float spriteWorld = sprite != null ? Mathf.Max(0.0001f, sprite.bounds.size.x) : 1f;
        c.startScale = size / spriteWorld;
        c.renderer.transform.position = new Vector3(position.x, position.y, -0.2f);
        c.renderer.transform.localScale = Vector3.one * c.startScale;
        c.renderer.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        c.renderer.color = color;
        c.renderer.enabled = true;
        c.velocity = velocity;
        c.spin = Random.Range(-540f, 540f);
        c.age = 0f;
        c.life = life;
        c.gravity = gravity;
        c.color = color;
        c.active = true;
    }

    /// <summary>타일이 0이 되어 홈(slot)으로 꺼질 때 잔잔한 파문 링을 번지게 한다.</summary>
    public void SlotRipple(Vector3 center, Color color, float tileWorld)
    {
        float intensity = GameplayFeedback.Intensity;
        if (intensity <= 0f || tileWorld <= 0.001f)
            return;
        ref Ripple r = ref ripples[rippleCursor];
        rippleCursor = (rippleCursor + 1) % RipplePoolSize;
        if (r.renderer == null || r.renderer.sprite == null)
            return;
        float spriteW = Mathf.Max(0.001f, r.renderer.sprite.bounds.size.x);
        r.baseScale = tileWorld / spriteW;
        r.startMult = 0.80f;
        r.endMult = 1.32f;
        r.age = 0f;
        r.life = 0.34f;
        Color tint = Color.Lerp(color, VisualTheme.InkSoft, 0.35f);
        tint.a = 0.55f * Mathf.Lerp(0.55f, 1f, intensity);
        r.color = tint;
        r.renderer.transform.position = new Vector3(center.x, center.y, -0.04f);
        r.renderer.transform.localScale = Vector3.one * (r.baseScale * r.startMult);
        r.renderer.color = tint;
        r.renderer.enabled = true;
        r.active = true;
    }

    /// <summary>실패 원인 타일들 둘레에 이중 스포트라이트 링을 맥동시켜 실패 이유를 즉시 짚어 준다.</summary>
    public void PlayFailureSpotlight(IReadOnlyList<Tile> culpritTiles, Color alertColor, float duration = 0.62f)
    {
        StopFailureSpotlight();
        if (culpritTiles == null || culpritTiles.Count == 0)
            return;

        int slot = 0;
        for (int i = 0; i < culpritTiles.Count && slot + 1 < SpotlightPoolSize; i++)
        {
            Tile tile = culpritTiles[i];
            if (tile == null)
                continue;
            SpriteRenderer sr = tile.GetComponent<SpriteRenderer>();
            float tileWorld = sr != null && sr.sprite != null
                ? sr.sprite.bounds.size.x * Mathf.Abs(tile.transform.lossyScale.x)
                : 1f;
            Vector3 center = tile.transform.position;

            for (int ringIdx = 0; ringIdx < 2 && slot < SpotlightPoolSize; ringIdx++)
            {
                ref SpotlightRing s = ref spotlights[slot++];
                if (s.renderer == null || s.renderer.sprite == null)
                    continue;
                float spriteW = Mathf.Max(0.001f, s.renderer.sprite.bounds.size.x);
                s.baseScale = tileWorld / spriteW;
                s.age = 0f;
                s.duration = Mathf.Max(0.25f, duration);
                s.delay = ringIdx * 0.12f;
                s.color = alertColor;
                s.renderer.transform.position = new Vector3(center.x, center.y, -0.18f);
                s.renderer.transform.localScale = Vector3.one * (s.baseScale * 1.02f);
                s.renderer.color = new Color(alertColor.r, alertColor.g, alertColor.b, 0f);
                s.renderer.enabled = true;
                s.active = true;
            }
        }
    }

    public void StopFailureSpotlight()
    {
        for (int i = 0; i < SpotlightPoolSize; i++)
        {
            spotlights[i].active = false;
            if (spotlights[i].renderer != null)
                spotlights[i].renderer.enabled = false;
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        float udt = Time.unscaledDeltaTime;
        for (int i = 0; i < PoolSize; i++)
        {
            ref Chunk c = ref chunks[i];
            if (!c.active)
                continue;
            c.age += dt;
            float t = c.age / Mathf.Max(0.01f, c.life);
            if (t >= 1f)
            {
                c.active = false;
                c.renderer.enabled = false;
                continue;
            }
            c.velocity += Vector3.down * c.gravity * dt;
            c.velocity *= 1f - Mathf.Clamp01(2.2f * dt);
            Transform tr = c.renderer.transform;
            tr.position += c.velocity * dt;
            tr.Rotate(0f, 0f, c.spin * dt);
            // 처음엔 살짝 커졌다가 줄어들며 사라진다(찰흙 조각 느낌).
            float scale = t < 0.15f ? Mathf.Lerp(0.7f, 1.1f, t / 0.15f) : Mathf.Lerp(1.1f, 0.2f, (t - 0.15f) / 0.85f);
            tr.localScale = Vector3.one * c.startScale * scale;
            Color col = c.color;
            col.a = t < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.6f) / 0.4f);
            c.renderer.color = col;
        }

        for (int i = 0; i < RipplePoolSize; i++)
        {
            ref Ripple r = ref ripples[i];
            if (!r.active)
                continue;
            r.age += dt;
            float t = r.age / Mathf.Max(0.01f, r.life);
            if (t >= 1f)
            {
                r.active = false;
                r.renderer.enabled = false;
                continue;
            }
            float ease = 1f - (1f - t) * (1f - t);
            r.renderer.transform.localScale = Vector3.one * (r.baseScale * Mathf.Lerp(r.startMult, r.endMult, ease));
            Color col = r.color;
            col.a = r.color.a * (1f - ease);
            r.renderer.color = col;
        }

        for (int i = 0; i < SpotlightPoolSize; i++)
        {
            ref SpotlightRing s = ref spotlights[i];
            if (!s.active)
                continue;
            s.age += udt;
            float localAge = s.age - s.delay;
            if (localAge < 0f)
                continue;
            if (s.age >= s.duration)
            {
                s.active = false;
                s.renderer.enabled = false;
                continue;
            }
            float cycle = Mathf.Repeat(localAge / 0.34f, 1f);
            float ease = 1f - (1f - cycle) * (1f - cycle);
            float scale = Mathf.Lerp(0.98f, 1.42f, ease);
            float endFade = Mathf.Clamp01((s.duration - s.age) / 0.14f);
            float alpha = (1f - ease) * 0.92f * endFade;
            s.renderer.transform.localScale = Vector3.one * (s.baseScale * scale);
            s.renderer.color = new Color(s.color.r, s.color.g, s.color.b, alpha);
        }
    }

    public void ClearAll()
    {
        for (int i = 0; i < PoolSize; i++)
        {
            chunks[i].active = false;
            if (chunks[i].renderer != null)
                chunks[i].renderer.enabled = false;
        }
        for (int i = 0; i < RipplePoolSize; i++)
        {
            ripples[i].active = false;
            if (ripples[i].renderer != null)
                ripples[i].renderer.enabled = false;
        }
        StopFailureSpotlight();
    }
}
