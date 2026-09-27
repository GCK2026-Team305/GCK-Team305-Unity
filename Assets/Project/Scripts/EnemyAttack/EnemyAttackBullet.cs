using UnityEngine;
using UnityEngine.SceneManagement;
using System;

public class EnemyAttackBullet : MonoBehaviour, ICurceEditable
{
    [SerializeField] Vector3 offset = Vector3.zero;
    [SerializeField] Data[] _data;

    GameplayTuning _tuningAsset;
    GameplayTuning.EnemyBulletAttackTuning tuning;
    GoalController _goal;

    public float minLimitX { get { EnsureTuning(); return tuning != null ? tuning.MinAttackDistance : 0f; } }
    public float maxLimitX { get { EnsureTuning(); return tuning != null ? tuning.MaxAttackDistance : 0f; } }
    public float minLimitY { get { EnsureTuning(); return tuning != null ? tuning.MinInterval : 0f; } }
    public float maxLimitY { get { EnsureTuning(); return tuning != null ? tuning.MaxInterval : 0f; } }
    public AnimationCurve curve { get { EnsureTuning(); return tuning?.IntervalCurve; } set { EnsureTuning(); if (tuning != null) tuning.IntervalCurve = value; } }
    public UnityEngine.Object curveOwner { get { EnsureTuning(); return _tuningAsset; } }

    [Serializable]
    public struct Data
    {
        [SerializeField] private GameObject _bullet;
        [SerializeField] private int _weight;

        public GameObject Bullet => _bullet;
        public int Weight => _weight;
    }

    GameObject _shotBullet;
    BikeController _bike;
    float _bikeSpeed;

    float time = 0.0f;

    void Start()
    {
        if (!EnsureTuning())
        {
            enabled = false;
            return;
        }
        _bike = GameObject.FindAnyObjectByType<BikeController>();
        _goal = GameObject.FindAnyObjectByType<GoalController>();
        if (_bike == null || _goal == null)
        {
            Debug.LogError("EnemyAttackBullet requires an active BikeController.", this);
            enabled = false;
        }
    }

    bool EnsureTuning()
    {
        if (tuning != null)
        {
            return true;
        }

        if (!GameplayTuningProvider.TryGet(out _tuningAsset))
        {
            return false;
        }

        tuning = _tuningAsset.EnemyAttacks.BulletAttack;
        return tuning != null;
    }

    // Update is called once per frame
    void Update()
    {
        // ゲームがスタートしていなければ、時間を進めない(撃たない)
        if (SceneManager.GetActiveScene().name != "BulletInstantiateTest")
        {
            if (!GameStartManager.IsGameStarted || PauseManager.IsPaused || _goal.HasReachedGoal) return;

        }

        if (_bike == null || tuning == null || gameObject.tag == "Untagged")
        {
            return;
        }

        Vector3 bikePos = _bike.transform.position;

        float distance = transform.position.z - bikePos.z;

        // バイクとの距離が_attackDistance未満だったらバイクを感知
        if (SceneManager.GetActiveScene().name == "BulletInstantiateTest" || (distance > tuning.MinAttackDistance && distance < tuning.MaxAttackDistance))
        {
            // Debug.Log($"[{gameObject.transform.parent.gameObject.name} > {gameObject.name}] EnemyAttackBullet: Player Detected! ( {(int)distance} meter )");
            float interval = Mathf.Clamp(tuning.IntervalCurve.Evaluate(distance), .01f, 1f);
            interval = (tuning.MaxInterval - tuning.MinInterval) * interval + tuning.MinInterval;

            if (interval > tuning.MaxInterval)
            {
                interval = tuning.MaxInterval;
            }
            if (interval < tuning.MinInterval)
            {
                interval = tuning.MinInterval;
            }

            if (time > interval)
            {
                if (tuning.RandomRollRange - 1 == UnityEngine.Random.Range(1, tuning.RandomRollRange))
                {
                    RandomBullet();
                    Vector3 spawnPosition = transform.position + offset;
                    Instantiate(_shotBullet, spawnPosition, Quaternion.Euler(-90.0f, 0.0f, 0.0f));
                    SoundManager.Instance?.PlaySeAtPosition(SoundCueType.EnemyBullet, spawnPosition);
                    time = 0;
                }
            }

            time += Time.deltaTime;
        }
        else
        {
            _bikeSpeed = _bike.CurrentSpeedMps;
            // if (SceneManager.GetActiveScene().name == "BulletInstantiateTest")


            float reachTime = distance / Mathf.Max(0.01f, _bikeSpeed * 3.6f);
            if (SceneManager.GetActiveScene().name == "BulletInstantiateTest" || (tuning.EnemyReachTime > reachTime && distance > tuning.MinAttackDistance))
            {

                if (time > 7.0f)
                {
                    if (tuning.RandomRollRange - 1 == UnityEngine.Random.Range(1, tuning.RandomRollRange))
                    {
                        Vector3 pos = new Vector3(transform.position.x, offset.y, _bike.transform.position.z + tuning.BulletReachTime * _bikeSpeed);
                        if (pos.z < _goal.transform.position.z)
                        {
                            RandomBullet();
                            Instantiate(_shotBullet, pos, Quaternion.Euler(-90.0f, 0.0f, 0.0f));
                            SoundManager.Instance?.PlaySeAtPosition(SoundCueType.EnemyBullet, pos);
                            time = 0;
                        }
                    }
                }

                time += Time.deltaTime;
            }
        }
    }

    void RandomBullet()
    {
        if (_data == null || _data.Length == 0)
        {
            Debug.LogWarning("弾のデータが設定されていません。");
            return;
        }

        int totalWeight = 0;
        foreach (var item in _data)
        {
            totalWeight += item.Weight;
        }

        int randomValue = UnityEngine.Random.Range(0, totalWeight);

        foreach (var item in _data)
        {
            if (randomValue < item.Weight)
            {
                _shotBullet = item.Bullet;
                return;
            }
            randomValue -= item.Weight;
        }
    }
}
