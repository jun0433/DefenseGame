using System;
using System.Collections.Generic;
using UnityEngine;

public enum Language { English = 0, Korean = 1 }

/// <summary>
/// 한국어 / 영어 번역. 영어 문장을 그대로 키로 쓰고, 한국어일 때만 표에서 바꿔 줍니다.
///   Loc.T("START WAVE")              → "웨이브 시작"
///   Loc.F("WAVE {0}", 3)             → "웨이브 3"
/// 언어는 PlayerPrefs 에 저장되며, 바뀌면 Loc.Changed 가 호출됩니다.
/// 씬에 있는 고정 문구는 LocalizedText 가 자동으로 붙어서 바뀝니다 (LocalizedText.cs).
/// 새 문구를 추가할 때는 아래 Korean 표에 한 줄만 추가하면 됩니다.
/// </summary>
public static class Loc
{
    private const string Key = "Settings.Language";

    private static bool loaded;
    private static Language current;

    public static event Action Changed;

    public static Language Current
    {
        get { Load(); return current; }
        set
        {
            Load();
            if (current == value) return;
            current = value;
            PlayerPrefs.SetInt(Key, (int)value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    public static bool IsKorean => Current == Language.Korean;

    public static void Toggle() => Current = IsKorean ? Language.English : Language.Korean;

    /// <summary>현재 언어 이름 (설정 창 버튼용)</summary>
    public static string CurrentName => IsKorean ? "한국어" : "English";

    public static string T(string en)
    {
        if (string.IsNullOrEmpty(en) || !IsKorean) return en;
        return Korean.TryGetValue(en, out var ko) ? ko : en;
    }

    public static string F(string enFormat, params object[] args) => string.Format(T(enFormat), args);

    public static bool HasKey(string en) => en != null && Korean.ContainsKey(en);

    private static void Load()
    {
        if (loaded) return;
        loaded = true;
        int def = Application.systemLanguage == SystemLanguage.Korean ? (int)Language.Korean : (int)Language.English;
        current = (Language)Mathf.Clamp(PlayerPrefs.GetInt(Key, def), 0, 1);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        loaded = false;
        Changed = null;
    }

    // ------------------------------------------------------------------ 번역표 (영어 → 한국어)
    private static readonly Dictionary<string, string> Korean = new Dictionary<string, string>
    {
        // ---- 타이틀 / 결과
        { "DEFENSE GAME", "디펜스 게임" },
        { "PLAY", "시작" },
        { "QUIT", "종료" },
        { "SURVIVE 40 WAVES", "40 웨이브를 버텨라" },
        { "SURVIVE {0} WAVES", "{0} 웨이브를 버텨라" },
        { "BEST: WAVE {0} / {1}", "최고 기록: {0} / {1} 웨이브" },
        { "GAME OVER", "게임 오버" },
        { "VICTORY!", "승리!" },
        { "STAGE CLEAR!", "스테이지 클리어!" },
        { "RETRY", "다시 하기" },
        { "RESTART", "재시작" },
        { "RESUME", "계속하기" },
        { "TITLE", "타이틀" },
        { "PAUSED", "일시정지" },
        { "NEW BEST!", "최고 기록!" },
        { "BEST {0}", "최고 {0}" },
        { "WAVES CLEARED", "클리어한 웨이브" },
        { "WAVES CLEARED  0 / 40", "클리어한 웨이브  0 / 40" },
        { "ENEMIES KILLED", "처치한 적" },
        { "GOLD EARNED", "획득한 골드" },
        { "PLAY TIME", "플레이 시간" },

        // ---- HUD
        { "HP", "체력" },
        { "GOLD", "골드" },
        { "WAVE", "웨이브" },
        { "ENEMY", "적" },
        { "STATUS", "상태" },
        { "TOWERS", "타워" },
        { "NEXT WAVE", "다음 웨이브" },
        { "NEXT WAVE IN 5", "5초 후 다음 웨이브" },
        { "NEXT WAVE IN {0}", "{0}초 후 다음 웨이브" },
        { "START WAVE", "웨이브 시작" },
        { "NEXT  {0}", "다음  {0}" },
        { "WAVE {0}", "웨이브 {0}" },
        { "WAVE 1", "웨이브 1" },
        { "BOSS", "보스" },
        { "BOSS + x{0}", "보스 + x{0}" },
        { "<color=#FF6060>BOSS</color> WAVE {0}", "<color=#FF6060>보스</color> 웨이브 {0}" },
        { "P  Pause      F  Speed x2      Space  Next wave", "P  일시정지      F  2배속      Space  다음 웨이브" },
        { "System : Not enough money", "골드가 부족합니다" },
        { "System: Not enough money", "골드가 부족합니다" },
        { "System : Invalid build tower", "여기에는 지을 수 없습니다" },

        // ---- 타워 상점 / 정보
        { "CANNON", "대포" },
        { "LASER", "레이저" },
        { "SLOW", "감속" },
        { "BUFF", "버프" },
        { "HEAVY GUNNER", "중화기병" },
        { "ARCANE MAGE", "비전 마법사" },
        { "FROST WITCH", "서리 마녀" },
        { "PRIEST", "사제" },
        { "Single target", "단일 공격" },
        { "Piercing beam", "관통 광선" },
        { "Slows enemies", "적 감속" },
        { "Boosts nearby towers", "주변 타워 강화" },
        { "Click a tower on the map\nto see its stats", "맵의 타워를 누르면\n정보가 표시됩니다" },
        { "TOWER INFO", "타워 정보" },
        { "UPGRADE", "강화" },
        { "SELL", "판매" },
        { "MAX", "최대" },
        { "Rate {0}s", "공격 간격 {0}초" },
        { "Rate -", "공격 간격 -" },
        { "Range {0}", "사거리 {0}" },
        { "Dmg", "공격력" },
        { "Splash", "폭발" },
        { "Ramp", "과충전" },
        { "Storm", "번개" },
        { "Slow {0}%", "감속 {0}%" },
        { "Dmg {0}/s", "피해 {0}/초" },
        { "Buff {0}%", "버프 {0}%" },
        { "Spd {0}%", "공속 {0}%" },
        { "CHOOSE UPGRADE", "강화 방향 선택" },
        { "CHOOSE UPGRADE  (Lv{0})", "강화 방향 선택  (Lv{0})" },
        { "CANCEL", "취소" },
        { "Success {0}%", "성공 {0}%" },

        // ---- 갈래 (TowerTemplateSO 의 name / description)
        { "Heavy Shell", "중포탄" },
        { "Huge hits. Explosions also deal 50% damage to nearby enemies.", "강력한 한 방. 폭발이 주변 적에게도 50% 피해를 줍니다." },
        { "Rapid Fire", "속사" },
        { "Fires 2.5x faster. Best single-target damage.", "2.5배 빠르게 발사. 단일 대상 피해 최강." },
        { "Overcharge", "과충전" },
        { "Damage keeps rising (up to +200%) while locked on the same target. Boss killer.", "같은 적을 계속 쏘면 피해가 최대 +200%까지 증가. 보스 사냥꾼." },
        { "Thunderstorm", "번개 폭풍" },
        { "Calls down lightning instead of a beam. Each bolt blasts every enemy around it.", "레이저 대신 번개를 떨어뜨려, 떨어진 자리 주변의 모든 적에게 한꺼번에 피해." },
        { "Deep Freeze", "급속 냉각" },
        { "Much stronger slow and a wider frost field.", "훨씬 강한 감속과 더 넓은 냉기 범위." },
        { "Frostbite", "동상" },
        { "Frost field also deals damage every second to all enemies inside.", "냉기 범위 안의 모든 적에게 매초 피해." },
        { "War Banner", "전투 깃발" },
        { "Much bigger damage boost for nearby attack towers.", "주변 공격 타워의 공격력을 크게 올립니다." },
        { "Overclock", "오버클럭" },
        { "Nearby attack towers also attack 30% / 50% faster.", "주변 공격 타워의 공격 속도도 30% / 50% 빨라집니다." },
        { "Cannon", "대포" },
        { "Laser", "레이저" },
        { "Slow", "감속" },
        { "Buff", "버프" },
        { "Heavy Gunner", "중화기병" },
        { "Arcane Mage", "비전 마법사" },
        { "Frost Witch", "서리 마녀" },
        { "Priest", "사제" },

        // ---- 타워 성격
        { "Hothead", "다혈질" },
        { "Attack speed +30%, but sometimes sulks and stops.", "공격 속도 +30%, 가끔 삐져서 멈춤" },
        { "Lucky", "행운아" },
        { "Upgrade success +15%p, great success x2.", "강화 성공률 +15%p, 대성공 2배" },
        { "Eagle Eye", "매의 눈" },
        { "Range +20%.", "사거리 +20%" },
        { "Fierce", "용맹" },
        { "Power +20%, upgrades cost 15% more.", "위력 +20%, 강화 비용 +15%" },
        { "Thrifty", "알뜰" },
        { "Upgrades cost 20% less.", "강화 비용 -20%" },
        { "Timid", "소심" },
        { "Power -10%, but a failed upgrade never drops a level and refunds half.", "위력 -10%, 강화 실패해도 레벨 유지 + 절반 환불" },
        { "Steady", "성실" },
        { "Power +8%. No surprises.", "위력 +8%, 무난함" },
        { "Sulking!", "삐짐!" },

        // ---- 강화 도박
        { "UPGRADE SUCCESS!", "강화 성공!" },
        { "GREAT SUCCESS! +1 STAR", "대성공! ★ +1" },
        { "UPGRADE FAILED... gold lost", "강화 실패... 골드 소실" },
        { "UPGRADE FAILED! Level dropped", "강화 실패! 레벨 하락" },
        { "UPGRADE FAILED! Star lost", "강화 실패! ★ 하나 잃음" },
        { "UPGRADE FAILED... half refunded", "강화 실패... 절반 환불" },

        // ---- 환경설정
        { "SETTINGS", "환경설정" },
        { "SOUND", "사운드" },
        { "MUSIC", "배경음" },
        { "SOUND FX", "효과음" },
        { "MUTE ALL", "전체 음소거" },
        { "VIBRATION", "진동" },
        { "SCREEN SHAKE", "화면 흔들림" },
        { "STRENGTH", "세기" },
        { "RESET", "초기화" },
        { "OK", "확인" },
        { "ON", "켬" },
        { "OFF", "끔" },
        { "LANGUAGE", "언어" },
    };
}
