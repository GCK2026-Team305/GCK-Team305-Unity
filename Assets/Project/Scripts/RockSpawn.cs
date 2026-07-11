using UnityEngine;

public class RockSpawn : MonoBehaviour
{
    [SerializeField] GameObject _spawnObject;
    [SerializeField] float _spawnInterval = 3.0f;
    [SerializeField] float _spawnDelay = 0.0f;
    [SerializeField] float _spawnDis = 500.0f;
    [SerializeField] Vector3 _scale = new Vector3(1.0f,1.0f,1.0f);

    bool _canSpawn = true;
    BikeController _bike;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _bike = GameObject.FindAnyObjectByType<BikeController>();
    }

    // Update is called once per frame
    void Update()
    {
        if (_canSpawn)
        {
            InvokeRepeating(nameof(SpawnObject), _spawnDelay, _spawnInterval);
            _canSpawn = false;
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

        if (dis < _spawnDis)
        { 
            GameObject obj = Instantiate(_spawnObject, transform.position, transform.rotation); 
            obj.transform.localScale = _scale;
        }
    }
}