using UnityEngine;

public class RockSpawn : MonoBehaviour
{
    [SerializeField] GameObject _spawnObject;
    [SerializeField] Vector3 _scale = new Vector3(1.0f,1.0f,1.0f);

    bool _canSpawn = true;
    BikeController _bike;
    GameplayTuning.RockSpawnerTuning tuning;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        tuning = gameplayTuning.Obstacles.RockSpawner;
        _bike = GameObject.FindAnyObjectByType<BikeController>();
        if (_bike == null)
        {
            Debug.LogError("RockSpawn requires an active BikeController.", this);
            enabled = false;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (_canSpawn)
        {
            InvokeRepeating(nameof(SpawnObject), tuning.Delay, tuning.Interval);
            _canSpawn = false;
        }

        if (_bike == null)
        {
            return;
        }

        float dis = transform.position.z - _bike.transform.position.z;
        if(dis < 0.0f)
        {
            CancelInvoke(nameof(SpawnObject));
        }
    }

    private void SpawnObject()
    {
        float dis = transform.position.z - _bike.transform.position.z;

        if (dis < tuning.ActivationDistance)
        { 
            GameObject obj = Instantiate(_spawnObject, transform.position, transform.rotation); 
            obj.transform.localScale = _scale;
        }
    }
}
