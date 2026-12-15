using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 몬스터가 기어나오는 시작 타일의 블랙홀.
/// 타이틀 화면 아치 속 소용돌이(Portal.png)와 같은 그림을 바닥에 눕혀(납작하게) 돌리고,
/// 반대로 도는 옅은 팔, 숨쉬듯 빛나는 테두리, 빨려 들어가는 돌 조각, 피어오르는 보라 불씨,
/// 가끔 어둠 속에서 깜빡이는 눈을 더합니다. 적이 나올 때마다 크게 일렁입니다 (EnemySpawner 가 NotifySpawn 호출).
/// 메뉴 Tools > DefenseGame > Apply Animated Floor & Spawn Portal 이 만들고 연결합니다.
/// </summary>
public class SpawnPortal : MonoBehaviour
{
    static readonly List<SpawnPortal> Active = new List<SpawnPortal>();

    /// <summary>position 근처의 블랙홀을 일렁이게 합니다 (없으면 아무 일도 안 함).</summary>
    public static void NotifySpawn(Vector3 position)
    {
        for (int i = 0; i < Active.Count; i++)
        {
            var p = Active[i];
            if (p == null) continue;
            Vector2 d = p.transform.position - position;
            if (d.sqrMagnitude <= p.notifyRadius * p.notifyRadius) p.Burst();
        }
    }

    [Header("Parts (Disc 안은 바닥에 눕힌 원판)")]
    public Transform swirl;
    public Transform veil;
    public SpriteRenderer veilRenderer;
    public Transform ring;
    public SpriteRenderer ringRenderer;
    public Transform[] shards;
    public SpriteRenderer[] shardRenderers;
    public SpriteRenderer eyes;
    public Transform[] motes;
    public SpriteRenderer[] moteRenderers;

    [Header("Swirl (타이틀 화면과 같은 값)")]
    public float swirlSpin = -40f;          // 도/초, 음수 = 시계 방향
    public float breathe = 0.03f;
    public float breatheSpeed = 2.2f;
    public float veilSpin = 25f;
    [Range(0f, 1f)] public float veilAlpha = 0.55f;

    [Header("Ring")]
    public float ringPulseSpeed = 3f;
    [Range(0f, 1f)] public float ringAlphaMin = 0.55f;
    [Range(0f, 1f)] public float ringAlphaMax = 0.9f;

    [Header("Shards (빨려 들어가는 돌 조각)")]
    public float shardCycle = 2.6f;         // 가장자리에서 가운데까지 걸리는 시간
    public float shardRadius = 0.42f;
    public float shardTurns = 0.875f;       // 들어가는 동안 도는 바퀴 수
    public float shardScale = 0.9f;

    [Header("Motes (피어오르는 불씨)")]
    public float moteLife = 1.8f;
    public float moteRise = 0.75f;
    public float moteSpread = 0.28f;
    public float moteScale = 0.9f;

    [Header("Eyes")]
    public Vector2 eyesEvery = new Vector2(3f, 6f);
    public float eyesShow = 1.6f;
    public float eyesScale = 0.55f;

    [Header("Spawn burst (적이 나올 때)")]
    public float burstSwirl = 0.12f;
    public float burstRing = 0.2f;
    public float burstDecay = 6f;
    public float notifyRadius = 1.5f;

    [Header("Time")]
    public bool useUnscaledTime = true;     // 일시정지/게임오버 중에도 계속 소용돌이

    float burst;
    float eyesTimer, eyesLeft;

    float Now => useUnscaledTime ? Time.unscaledTime : Time.time;
    float Dt => useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

    void OnEnable()
    {
        Active.Add(this);
        eyesTimer = Random.Range(eyesEvery.x, eyesEvery.y);
        eyesLeft = 0f;
        if (eyes != null) eyes.enabled = false;
    }

    void OnDisable() => Active.Remove(this);

    /// <summary>적이 나올 때: 소용돌이가 부풀고 테두리가 번쩍.</summary>
    public void Burst()
    {
        burst = 1f;
        if (eyes != null) { eyesLeft = 0f; eyes.enabled = false; }   // 나오는 순간엔 눈을 감음
    }

    void Update()
    {
        float t = Now, dt = Dt;
        burst = Mathf.Max(0f, burst - burst * burstDecay * dt - 0.02f * dt);

        // 소용돌이 (타이틀과 같은 회전/호흡)
        float s = 1f + breathe * Mathf.Sin(t * breatheSpeed) + burstSwirl * burst;
        if (swirl != null)
        {
            swirl.localEulerAngles = new Vector3(0f, 0f, t * swirlSpin);
            swirl.localScale = new Vector3(s, s, 1f);
        }
        if (veil != null)
        {
            veil.localEulerAngles = new Vector3(0f, 0f, t * veilSpin);
            veil.localScale = new Vector3(s * 0.96f, s * 0.96f, 1f);
        }
        if (veilRenderer != null) SetAlpha(veilRenderer, veilAlpha + 0.25f * Mathf.Sin(t * 1.3f));

        // 테두리
        float rp = 0.5f + 0.5f * Mathf.Sin(t * ringPulseSpeed);
        if (ring != null)
        {
            float rs = 0.97f + 0.03f * rp + burstRing * burst;
            ring.localScale = new Vector3(rs, rs, 1f);
        }
        if (ringRenderer != null) SetAlpha(ringRenderer, Mathf.Clamp01(Mathf.Lerp(ringAlphaMin, ringAlphaMax, rp) + 0.5f * burst));

        // 빨려 들어가는 돌 조각
        if (shards != null)
        {
            for (int i = 0; i < shards.Length; i++)
            {
                if (shards[i] == null) continue;
                float p = Mathf.Repeat(t / Mathf.Max(0.1f, shardCycle * (1f - 0.4f * burst)) + (float)i / shards.Length, 1f);
                float a = i * 2.1f + p * shardTurns * Mathf.PI * 2f;
                float r = shardRadius * (1f - Mathf.Pow(p, 1.6f));
                shards[i].localPosition = new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), 0f);
                shards[i].localEulerAngles = new Vector3(0f, 0f, -p * 360f);
                float sc = shardScale * Mathf.Pow(1f - p, 0.7f) + 0.05f;
                shards[i].localScale = new Vector3(sc, sc, 1f);
                if (shardRenderers != null && i < shardRenderers.Length && shardRenderers[i] != null)
                    SetAlpha(shardRenderers[i], Mathf.Clamp01((1f - p) * 4f));
            }
        }

        // 피어오르는 불씨
        if (motes != null)
        {
            for (int i = 0; i < motes.Length; i++)
            {
                if (motes[i] == null) continue;
                float p = Mathf.Repeat(t / moteLife + (float)i / motes.Length, 1f);
                float ox = Mathf.Sin(i * 7.3f) * moteSpread + 0.05f * Mathf.Sin(t * 3f + i);
                float oy = Mathf.Cos(i * 3.1f) * moteSpread * 0.43f;
                motes[i].localPosition = new Vector3(ox, oy + p * moteRise, 0f);
                float sc = (1f - p) * moteScale + 0.2f;
                motes[i].localScale = new Vector3(sc, sc, 1f);
                if (moteRenderers != null && i < moteRenderers.Length && moteRenderers[i] != null)
                    SetAlpha(moteRenderers[i], Mathf.Clamp01(Mathf.Min((1f - p) * 2.5f, p * 6f)));
            }
        }

        // 어둠 속의 눈 (가끔 나타나 한 번 깜빡이고 사라짐)
        if (eyes != null)
        {
            if (eyesLeft > 0f)
            {
                eyesLeft -= dt;
                float k = eyesShow - eyesLeft;                       // 나타난 뒤 지난 시간
                bool blink = k > eyesShow * 0.5f && k < eyesShow * 0.5f + 0.09f;
                eyes.enabled = eyesLeft > 0f && !blink;
            }
            else
            {
                eyesTimer -= dt;
                if (eyesTimer <= 0f)
                {
                    eyesTimer = Random.Range(eyesEvery.x, eyesEvery.y);
                    eyesLeft = eyesShow;
                    eyes.transform.localScale = new Vector3(eyesScale, eyesScale, 1f);
                }
            }
        }
    }

    static void SetAlpha(SpriteRenderer sr, float a)
    {
        var c = sr.color;
        c.a = a;
        sr.color = c;
    }
}
