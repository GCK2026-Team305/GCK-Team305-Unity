using UnityEngine;

public class EnemyAttackBullet : MonoBehaviour, ICurceEditable
{
    [SerializeField] GameObject _bullet;
    [SerializeField] Vector3 offset = Vector3.zero;


    [SerializeField] float _minAttackDistance = 0.0f;
    [SerializeField] float _maxAttackDistance = 100.0f;
    [SerializeField] float _minInterval = 1.0f;
    [SerializeField] float _maxInterval = 10.0f;
    [SerializeField] AnimationCurve _attackIntarvalCurve = new AnimationCurve(new Keyframe(0.0f, 1.0f), new Keyframe(100.0f, 10.0f));

    [SerializeField] float _enemyReachTime = 10.0f;
    [SerializeField] float _bulletReachTime = 5.0f;

    public float minLimitX => _minAttackDistance;
    public float maxLimitX => _maxAttackDistance;
    public float minLimitY => _minInterval;
    public float maxLimitY => _maxInterval;
    public AnimationCurve curve { get => _attackIntarvalCurve; set => _attackIntarvalCurve = value; }

    [SerializeField]
    int ramdom = 600;

    BikeController _bike;
    float _bikeSpeed;

    float time = 0.0f;

    //[SerializeField, HideInInspector] float _oldMinX;
    //[SerializeField, HideInInspector] float _oldMaxX;
    //[SerializeField, HideInInspector] float _oldMinY;
    //[SerializeField, HideInInspector] float _oldMaxY;
    //[SerializeField, HideInInspector] bool _isInitialized;

    //// インスペクターで数値を書き換えた瞬間に、Unityが自動で実行する関数
    //private void OnValidate()
    //{
    //    // 初めてこのスクリプトを付けた時は、今の数値を記憶して終了
    //    if (!_isInitialized)
    //    {
    //        SaveCurrentLimits();
    //        _isInitialized = true;
    //        return;
    //    }

    //    // 横軸か縦軸の限界値が書き換わったかチェック
    //    if (_minAttackDistance != _oldMinX || _maxAttackDistance != _oldMaxX ||
    //        _minInterval != _oldMinY || _maxInterval != _oldMaxY)
    //    {
    //        // 比率を計算してカーブを自動伸縮させる
    //        ScaleCurve();
    //        // 次の変化に備えて、今の数値を新しく記憶する
    //        SaveCurrentLimits();
    //    }
    //}

    //// 現在の限界値を隠し変数にセーブする
    //private void SaveCurrentLimits()
    //{
    //    _oldMinX = _minAttackDistance;
    //    _oldMaxX = _maxAttackDistance;
    //    _oldMinY = _minInterval;
    //    _oldMaxY = _maxInterval;
    //}

    //// カーブのすべての点を比率通りにリサイズする魔法の計算
    //private void ScaleCurve()
    //{
    //    float oldWidthX = _oldMaxX - _oldMinX;
    //    float newWidthX = _maxAttackDistance - _minAttackDistance;
    //    float oldWidthY = _oldMaxY - _oldMinY;
    //    float newWidthY = _maxInterval - _minInterval;

    //    // エラー（ゼロ除算）防止
    //    if (oldWidthX <= 0) oldWidthX = 1f;
    //    if (oldWidthY <= 0) oldWidthY = 1f;

    //    // カーブを形作っている「点（キーフレーム）」をすべて取り出す
    //    Keyframe[] keys = _attackIntarvalCurve.keys;

    //    // 線のなめらかな傾き（接線）を壊さないための補正倍率
    //    float tangentScale = (newWidthY * oldWidthX) / (oldWidthY * newWidthX);

    //    for (int i = 0; i < keys.Length; i++)
    //    {
    //        // X軸（距離）の位置を、古い幅の何％の位置だったか計算し、新しい幅の同じ％の位置にスライド
    //        float pctX = (keys[i].time - _oldMinX) / oldWidthX;
    //        keys[i].time = _minAttackDistance + (pctX * newWidthX);

    //        // Y軸（間隔）の位置も同様に％で計算してスライド
    //        float pctY = (keys[i].value - _oldMinY) / oldWidthY;
    //        keys[i].value = _minInterval + (pctY * newWidthY);

    //        // 線の傾き（カーブの引き延ばし倍率）も合わせて補正
    //        keys[i].inTangent *= tangentScale;
    //        keys[i].outTangent *= tangentScale;
    //    }

    //    // 計算し直した点をカーブに書き戻す
    //    _attackIntarvalCurve.keys = keys;
    //}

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

        Vector3 bikePos = _bike.transform.position;

        float distance = transform.position.z - bikePos.z;

        // バイクとの距離が_attackDistance未満だったらバイクを感知
        if (distance > _minAttackDistance && distance < _maxAttackDistance)
        {
            // Debug.Log($"[{gameObject.transform.parent.gameObject.name} > {gameObject.name}] EnemyAttackBullet: Player Detected! ( {(int)distance} meter )");
            float interval = Mathf.Clamp(_attackIntarvalCurve.Evaluate(distance), .01f, 1f);
            interval = (_maxInterval - _minInterval) * interval + _minInterval;

            if (interval > _maxInterval)
            {
                interval = _maxInterval;
            }
            if (interval < _minInterval)
            {
                interval = _minInterval;
            }

            if (time > interval)
            {
                if (ramdom - 1 == Random.Range(1, ramdom))
                {
                    Instantiate(_bullet, transform.position + offset, Quaternion.identity);
                    time = 0;
                }
            }

            time += Time.deltaTime;
        }
        else
        {
            _bikeSpeed = _bike.CurrentSpeedMps;

            if (_enemyReachTime > distance / (_bikeSpeed * 3.6f) && distance > _minAttackDistance)
            {
                
                if (time > 7.0f)
                {
                    if (ramdom - 1 == Random.Range(1, ramdom))
                    {
                        Vector3 pos = new Vector3(transform.position.x, offset.y, _bike.transform.position.z + _bulletReachTime * _bikeSpeed);
                        Instantiate(_bullet, pos, Quaternion.identity);
                        time = 0;
                    }
                }

                time += Time.deltaTime;
            }
        }
    }
}
