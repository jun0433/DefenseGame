using UnityEngine;

/// <summary>SlowTower의 자식 트리거. 범위에 들어온 적에게 감속을 등록/해제</summary>
public class Slow : MonoBehaviour
{
    private SlowTower slowTower;

    private void Awake()
    {
        slowTower = GetComponentInParent<SlowTower>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Enemy")) return;

        collision.GetComponent<Enemy>().AddSlow(slowTower);
        AudioManager.Play(SFX.SlowFrost);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!collision.CompareTag("Enemy")) return;

        collision.GetComponent<Enemy>().RemoveSlow(slowTower);
    }
}
