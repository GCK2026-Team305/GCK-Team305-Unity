using UnityEngine;

public class EnemyAttackBullet : MonoBehaviour
{
    [SerializeField]
    int _interval = 100;
    [SerializeField]
    GameObject _bullet;

    int time = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
       
    }

    // Update is called once per frame
    void Update()
    {
        if (time > _interval)
        {
            Instantiate(_bullet,transform.position, Quaternion.identity);
            time = 0;
        }

        time++;
    }
}
