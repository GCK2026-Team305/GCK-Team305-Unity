using UnityEngine;

public class EnemyAttackMeteo : MonoBehaviour
{
    [SerializeField]
    float _interval = 20.0f;
    [SerializeField]
    GameObject _meteo;

    float time = 0;

    BikeController _bike;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _bike = GameObject.FindAnyObjectByType<BikeController>();
    }

    // Update is called once per frame
    void Update()
    {
        // ゲームがスタートしていなければ、時間を進めない(撃たない)
        if (!GameStartManager.IsGameStarted || PauseManager.IsPaused) return;

        if (time > _interval)
        {
            Instantiate(_meteo, new Vector3(_bike.transform.position.x, 10.0f, _bike.transform.position.z + 10.0f), Quaternion.identity);
            time = 0;
        }

        time += Time.deltaTime;
    }
}
