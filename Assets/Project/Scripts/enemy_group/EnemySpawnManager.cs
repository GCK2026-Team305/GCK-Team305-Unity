using System.Collections.Generic;
using UnityEngine;

public class EnemySpawnManager : MonoBehaviour
{
    [SerializeField] private Transform _playerTransform;
    [SerializeField] private List<GameObject> _enemyPrefabs = new List<GameObject>();

    //Å‰‚Ì“G‚ÌƒXƒ|[ƒ“ˆÊ’u
    [SerializeField] private float _firstSpawnDistance = 20f;
    //O‚Â‚ÌW’c‚ÌŠÔŠu
    [SerializeField] private float _enemySpawnIntervalZ = 15f;
    //“G‚ÌW’c‚ğ’Ê‚è‰ß‚¬‚Ä‚©‚ç—£‚ê‚½‹——£‚ÅÁ‚¦‚é
    [SerializeField] private float _enemyDeleteDistanceBehindPlayer = 40f;

    //“G‚ğ’Ç‰Á‰Â”\List
    private readonly List<GameObject> _spawnedEnemies = new List<GameObject>();

    private void Start()
    {
        SpawnRegisteredEnemies();
    }

    private void Update()
    {
        DeletePassedEnemies();
    }

    private void SpawnRegisteredEnemies()
    {
        if (_playerTransform == null || _enemyPrefabs.Count == 0)
        {
            return;
        }

        for (int i = 0; i < _enemyPrefabs.Count; i++)
        {
            GameObject enemyPrefab = _enemyPrefabs[i];

            if (enemyPrefab == null)
            {
                continue;
            }

            Vector3 spawnPosition = new Vector3(
                _playerTransform.position.x,
                _playerTransform.position.y,
                _playerTransform.position.z + _firstSpawnDistance + (_enemySpawnIntervalZ * i)
            );

            GameObject enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
            _spawnedEnemies.Add(enemy);
        }
    }

    private void DeletePassedEnemies()
    {
        if (_playerTransform == null)
        {
            return;
        }

        for (int i = _spawnedEnemies.Count - 1; i >= 0; i--)
        {
            GameObject enemy = _spawnedEnemies[i];

            if (enemy == null)
            {
                _spawnedEnemies.RemoveAt(i);
                continue;
            }

            bool isFarBehindPlayer = enemy.transform.position.z
                < _playerTransform.position.z - _enemyDeleteDistanceBehindPlayer;

            if (isFarBehindPlayer)
            {
                Destroy(enemy);
                _spawnedEnemies.RemoveAt(i);
            }
        }
    }
}