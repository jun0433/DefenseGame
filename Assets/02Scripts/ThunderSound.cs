using UnityEngine;

/// <summary>
/// 코드로 만드는 기본 천둥 소리. AudioManager 의 Lightning 칸에 오디오 파일을 넣으면 그 파일이 대신 쓰임.
/// 날카로운 "짝" 소리(잡음) + 낮게 울리는 소리(저역 통과 잡음, 내려가는 저음)
/// </summary>
public static class ThunderSound
{
    private const int SampleRate = 44100;
    private const float Length = 0.75f;

    public static AudioClip Create()
    {
        var data = new float[(int)(SampleRate * Length)];
        var random = new System.Random(7);
        float low = 0f, phase = 0f, peak = 0.0001f;

        for (int i = 0; i < data.Length; ++i)
        {
            float t = (float)i / SampleRate;
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            low += (noise - low) * 0.035f;
            phase += 2f * Mathf.PI * Mathf.Lerp(130f, 42f, Mathf.Clamp01(t * 5f)) / SampleRate;

            float crack = noise * (Mathf.Exp(-t * 55f) + 0.35f * Mathf.Exp(-Mathf.Abs(t - 0.06f) * 90f));
            float rumble = low * 3.2f * Mathf.Exp(-t * 6f);
            float boom = Mathf.Sin(phase) * 0.55f * Mathf.Exp(-t * 9f);
            float fadeOut = Mathf.Clamp01((Length - t) / 0.1f);

            data[i] = (crack * 0.8f + rumble + boom) * fadeOut;
            peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        }
        for (int i = 0; i < data.Length; ++i) data[i] *= 0.9f / peak;

        var clip = AudioClip.Create("Thunder (generated)", data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
