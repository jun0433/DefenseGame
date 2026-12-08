using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

/// <summary>
/// 기기 진동.
/// - Android: Vibrator + VibrationEffect 로 길이(ms)와 세기(1~255) 지정
/// - iOS: Handheld.Vibrate (세기 조절 불가)
/// - PC/콘솔: 연결된 게임패드가 있으면 모터 진동
/// GameSettings.Vibration 이 꺼져 있으면 아무것도 하지 않습니다.
/// (Android 빌드에서 Handheld.Vibrate 를 참조하므로 VIBRATE 권한은 Unity 가 자동으로 추가)
/// </summary>
public static class Haptics
{
#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject vibrator;
    private static bool androidInit;
    private static bool hasAmplitudeControl;
#endif

    /// <param name="durationMs">진동 길이 (밀리초)</param>
    /// <param name="strength01">진동 세기 0~1 (GameSettings.FeedbackStrength 가 추가로 곱해짐)</param>
    public static void Vibrate(int durationMs, float strength01)
    {
        if (!GameSettings.Vibration) return;
        float strength = Mathf.Clamp01(strength01 * GameSettings.FeedbackStrength);
        if (strength <= 0.01f || durationMs <= 0) return;

        RumbleGamepad(durationMs, strength);

#if UNITY_ANDROID && !UNITY_EDITOR
        VibrateAndroid(durationMs, strength);
#elif UNITY_IOS && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }

    // ------------------------------------------------------------------ Gamepad
    private static Coroutine rumbleRoutine;

    private static void RumbleGamepad(int durationMs, float strength)
    {
        var pad = Gamepad.current;
        if (pad == null) return;
        var runner = HitFeedback.HasInstance ? (MonoBehaviour)HitFeedback.Instance : null;
        if (runner == null) return;     // 모터를 꺼줄 코루틴을 돌릴 곳이 없으면 생략

        if (rumbleRoutine != null) runner.StopCoroutine(rumbleRoutine);
        rumbleRoutine = runner.StartCoroutine(RumbleRoutine(pad, durationMs / 1000f, strength));
    }

    private static IEnumerator RumbleRoutine(Gamepad pad, float seconds, float strength)
    {
        pad.SetMotorSpeeds(strength * 0.6f, strength);
        yield return new WaitForSecondsRealtime(seconds);
        if (pad != null) pad.SetMotorSpeeds(0f, 0f);
        rumbleRoutine = null;
    }

    // ------------------------------------------------------------------ Android
#if UNITY_ANDROID && !UNITY_EDITOR
    private static void VibrateAndroid(int durationMs, float strength)
    {
        if (!androidInit)
        {
            androidInit = true;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                if (vibrator != null) hasAmplitudeControl = vibrator.Call<bool>("hasAmplitudeControl");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Haptics] Vibrator 초기화 실패: " + e.Message);
                vibrator = null;
            }
        }

        if (vibrator == null)
        {
            Handheld.Vibrate();
            return;
        }

        try
        {
            // 세기 조절을 지원하지 않는 기기는 세기만큼 길이를 줄여서 약하게 느껴지도록
            int amplitude = hasAmplitudeControl ? Mathf.Clamp(Mathf.RoundToInt(strength * 255f), 1, 255) : -1;
            long ms = hasAmplitudeControl ? durationMs : Mathf.Max(15, Mathf.RoundToInt(durationMs * strength));
            using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
            using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude))
            {
                vibrator.Call("vibrate", effect);
            }
        }
        catch (System.Exception)
        {
            Handheld.Vibrate();
        }
    }
#endif
}
