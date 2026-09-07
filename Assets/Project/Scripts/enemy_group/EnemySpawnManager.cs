using System.Collections.Generic;
using UnityEngine;

public class EnemySpawnManager : MonoBehaviour
{
    [SerializeField] private Transform _playerTransform;
    [SerializeField] private List<GameObject> _enemyPrefabs = new List<GameObject>();

    //最初の敵のスポーン位置
    [SerializeField] private float _firstSpawnDistance = 20f;
    //三つの集団の間隔
    [SerializeField] private float _enemySpawnIntervalZ = 15f;
    //敵の集団を通り過ぎてから離れた距離で消える
    [SerializeField] private float _enemyDeleteDistanceBehindPlayer = 40f;

    //敵を追加可能List
    private readonly List<GameObject> _spawnedEnemies = new List<GameObject>();

    GoalController _goal;

    // シーン上の演出カメラを登録するための変数
    [SerializeField] private GameObject _actionCamera;

    private void Start()
    {
        _goal = GameObject.FindAnyObjectByType<GoalController>();
        SpawnRegisteredEnemies();
    }

    private void Update()
    {
        if (PauseManager.IsPaused)
        {
            return;
        }

        DeletePassedEnemies();
    }

    private void SpawnRegisteredEnemies()
    {
        if (_playerTransform == null || _enemyPrefabs.Count == 0 || _goal.HasReachedGoal)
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
            AttachSlowMotionState(enemy);
            _spawnedEnemies.Add(enemy);

            // i が最後のインデックスなら、最後の群れとしてフラグを立てる
            if (i == _enemyPrefabs.Count - 1)
            {
                EnemyGroupSlowMotionState slowMotionState = enemy.GetComponent<EnemyGroupSlowMotionState>();
                if (slowMotionState != null)
                {
                    slowMotionState.IsLastGroup = true;
                    // マネージャーが持っているカメラを渡す
                    slowMotionState.ActionCamera = _actionCamera;
                }
            }

            if (GameManager.Instance != null)
            {
                int enemyCount = enemyPrefab.transform.childCount;
                GameManager.Instance.AddTotalEnemy(enemyCount);
            }
        }
    }

    private static void AttachSlowMotionState(GameObject enemyGroup)
    {
        EnemyGroupSlowMotionState slowMotionState =
            enemyGroup.GetComponent<EnemyGroupSlowMotionState>();
        if (slowMotionState == null)
        {
            slowMotionState = enemyGroup.AddComponent<EnemyGroupSlowMotionState>();
        }

        EnemyKnockbackController[] enemies =
            enemyGroup.GetComponentsInChildren<EnemyKnockbackController>(true);
        for (int i = 0; i < enemies.Length; i++)
        {
            enemies[i].SetGroupSlowMotionState(slowMotionState);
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

