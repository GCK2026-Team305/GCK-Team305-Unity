using UnityEngine;

public class EnemyAttackBullet : MonoBehaviour
{
    [SerializeField]
    int _interval = 200;
    [SerializeField]
    GameObject _bullet;
    [SerializeField] Vector3 offset = Vector3.zero;

    int ramdom = 600;

    int time = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        // ゲームがスタートしていなければ、時間を進めない(撃たない)
        if (!GameStartManager.IsGameStarted) return;

        if (time > _interval)
        {
            if (ramdom - 1 == Random.Range(1, ramdom))
            {
                Instantiate(_bullet, transform.position + offset, Quaternion.identity);
                time = 0;
            }
        }

        time++;
    }
}
