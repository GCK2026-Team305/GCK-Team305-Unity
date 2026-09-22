using UnityEngine;
// ノックバックさせる敵の数を管理する。
public class EnemyKnockBackCounter : MonoBehaviour
{
    public static EnemyKnockBackCounter Instance { get; private set; }
    [SerializeField] private int _maxKBEnemy = 10;
    int _kBEnemyCount = 0;
    void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        Debug.Log(_kBEnemyCount);
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
    public void CountKnockBack()
    { 
        ++_kBEnemyCount;
    }
    public void DecreaseKnockBackCount()
    {
        --_kBEnemyCount;
    }
    public void ResetKnockBackCount()
    {
        _kBEnemyCount = 0;
    }
    public bool CanKnockBack()
    {
        return _kBEnemyCount < _maxKBEnemy;
    }
}
