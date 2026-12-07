using UnityEngine;
using UnityEngine.UI;

public class EnemyHPViewer : MonoBehaviour
{
    private EnemyHP enemyHP;
    private Slider slider;

    private void Awake()
    {
        slider = GetComponent<Slider>();
    }

    public void Setup(EnemyHP enemyHP)
    {
        this.enemyHP = enemyHP;
        slider.value = 1f;
    }

    private void Update()
    {
        if (enemyHP == null) return;
        slider.value = enemyHP.CurrentHP / enemyHP.MaxHP;
    }
}
