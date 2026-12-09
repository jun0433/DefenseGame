#if UNITY_EDITOR
using UnityEditor;

/// <summary>
/// 메뉴: Tools > DefenseGame > Import Boss Sprites
/// 보스 4종 이미지만 다시 적용합니다. 이미지는 이제 다크 판타지 아트 데이터에서 가져옵니다
/// (Tools/ArtGen/DarkFantasy/data, 전체 적용은 Tools > DefenseGame > Apply Dark Fantasy Art).
/// Update Game Loop UI 메뉴가 이 함수를 같이 부르므로, 예전 보스 이미지로 되돌아가지 않습니다.
/// </summary>
public static class BossSpriteImporter
{
    [MenuItem("Tools/DefenseGame/Import Boss Sprites")]
    public static void Import() => DarkFantasyArtImporter.Apply("Assets/Textures/Enemy/Boss_");
}
#endif
