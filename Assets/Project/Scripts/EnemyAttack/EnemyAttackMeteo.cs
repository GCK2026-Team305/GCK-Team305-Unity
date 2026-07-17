using UnityEngine;

public class EnemyAttackMeteo : MonoBehaviour
{
    [SerializeField]
    GameObject _meteo;

    float time = 0;

    BikeController _bike;
    GameplayTuning.EnemyMeteoAttackTuning tuning;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        tuning = gameplayTuning.EnemyAttacks.MeteoAttack;
        _bike = GameObject.FindAnyObjectByType<BikeController>();
        if (_bike == null)
        {
            Debug.LogError("EnemyAttackMeteo requires an active BikeController.", this);
            enabled = false;
        }
    }

    // Update is called once per frame
    void Update()
    {
        // ゲームがスタートしていなければ、時間を進めない(撃たない)
        if (!GameStartManager.IsGameStarted || PauseManager.IsPaused) return;

        if (_bike != null && time > tuning.Interval)
        {
            Vector3 spawnPosition = new Vector3(
                _bike.transform.position.x,
                10.0f,
                _bike.transform.position.z + 10.0f
            );
            Instantiate(_meteo, spawnPosition, Quaternion.identity);
            SoundManager.Instance?.PlaySeAtPosition(SoundCueType.DangerAlert, spawnPosition);
            time = 0;
        }

        time += Time.deltaTime;
    }
}
