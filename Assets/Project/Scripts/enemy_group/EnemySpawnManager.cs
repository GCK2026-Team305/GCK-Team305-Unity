using System.Collections.Generic;
using UnityEngine;

public class EnemySpawnManager : MonoBehaviour
{
    //ƒvƒŒƒCƒ„[“o˜^
    [SerializeField] private Transform _playerTransform;

    [SerializeField] private List<GameObject> _enemyPrefabs = new List<GameObject>();

    [SerializeField] private int _maxSpawnCount = 3;
    //Å‰‚ÌƒXƒ|[ƒ“ˆÊ’u
    [SerializeField] private float _firstSpawnDistance = 20f;
    //“G‚Ì¢Š«ŠÔŠu
    [SerializeField] private float _spawnInterval = 15f;
    //ƒvƒŒƒCƒ„[‚ª‰ß‚¬‚Ä‚©‚çÁ‚¦‚é‚Ü‚Å‚Ì‹——£
    [SerializeField] private float _deleteBehindDistance = 5f;

    //“G‚Ì¢Š«“o˜^
    private readonly List<GameObject> _spawnedEnemies = new List<GameObject>();
    private float _nextSpawnZ;

    private void Start()
    {
        _nextSpawnZ = _playerTransform.position.z + _firstSpawnDistance;

        SpawnEnemiesUntilMaxCount();
    }

    private void Update()
    {
        DeletePassedEnemies();
        SpawnEnemiesUntilMaxCount();
    }

    private void DeletePassedEnemies()
    {
        for (int i = _spawnedEnemies.Count - 1; i >= 0; i--)
        {
            GameObject enemy = _spawnedEnemies[i];

            if (enemy == null)
            {
                _spawnedEnemies.RemoveAt(i);
                continue;
            }

            bool isPassedEnemy = enemy.transform.position.z < _playerTransform.position.z - _deleteBehindDistance;

            if (isPassedEnemy)
            {
                Destroy(enemy);
                _spawnedEnemies.RemoveAt(i);
            }
        }
    }

    private void SpawnEnemiesUntilMaxCount()
    {
        if (_playerTransform == null || _enemyPrefabs.Count == 0)
        {
            return;
        }

        while (_spawnedEnemies.Count < _maxSpawnCount)
        {
            SpawnRandomEnemy();
        }
    }

    private void SpawnRandomEnemy()
    {
        int randomIndex = Random.Range(0, _enemyPrefabs.Count);
        GameObject enemyPrefab = _enemyPrefabs[randomIndex];

        Vector3 spawnPosition = new Vector3(
            _playerTransform.position.x,
            _playerTransform.position.y,
            _nextSpawnZ
        );

        GameObject enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
        _spawnedEnemies.Add(enemy);

        _nextSpawnZ += _spawnInterval;
    }
}