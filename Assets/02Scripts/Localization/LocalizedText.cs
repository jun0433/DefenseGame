using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// 씬에 고정으로 적힌 문구(버튼 이름, 제목 등)를 현재 언어로 바꿔 줍니다.
/// 처음 붙을 때의 글자(영어)를 키로 기억하고, 언어가 바뀌면 Loc.T(키)로 다시 씁니다.
/// 코드가 글자를 다른 내용으로 바꿔 둔 상태(예: "WAVE 3")라면 건드리지 않습니다.
///
/// 따로 붙일 필요 없음: 씬이 열리면 번역표에 있는 문구를 가진 TMP 텍스트에 자동으로 붙습니다.
/// </summary>
[DisallowMultipleComponent]
public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string key;     // 영어 원문 (비워 두면 처음 글자를 사용)

    private TMP_Text text;
    private string lastApplied;

    public void Init(string englishKey)
    {
        key = englishKey;
        if (text == null) text = GetComponent<TMP_Text>();
        lastApplied = text != null ? text.text : null;
        Apply();
    }

    private void Awake()
    {
        text = GetComponent<TMP_Text>();
        if (text == null) return;
        if (string.IsNullOrEmpty(key)) key = text.text;
        if (lastApplied == null) lastApplied = text.text;
    }

    private void OnEnable()
    {
        Loc.Changed += Apply;
        Apply();
    }

    private void OnDisable() => Loc.Changed -= Apply;

    public void Apply()
    {
        if (text == null || string.IsNullOrEmpty(key)) return;
        // 코드가 다른 내용으로 바꿔 둔 텍스트는 그대로 둠
        if (text.text != lastApplied && text.text != key) return;
        string value = Loc.T(key);
        if (text.text != value) text.text = value;
        lastApplied = value;
    }

    // ------------------------------------------------------------------ 자동 부착
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        for (int i = 0; i < SceneManager.sceneCount; ++i) AttachAll(SceneManager.GetSceneAt(i));
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AttachAll(scene);

    private static void AttachAll(Scene scene)
    {
        if (!scene.isLoaded) return;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.GetComponent<LocalizedText>() != null) continue;
                string english = t.text;
                if (!Loc.HasKey(english)) continue;
                // 주의: AddComponent 하는 순간 (켜진 오브젝트면) OnEnable 에서 이미 번역되므로,
                // 영어 원문을 미리 받아 둔 값으로 Init 해야 키가 한국어로 바뀌어 버리지 않음
                t.gameObject.AddComponent<LocalizedText>().Init(english);
            }
        }
    }
}
