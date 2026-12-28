// Periodically spawns zombies on the NavMesh up to the current level's limit.
// Used on the SpawnManager object in Level01.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class SpawnManager : MonoBehaviour
{
    [SerializeField] private GameObject zombiePrefab;
    [SerializeField] private float spawnInterval = 2f;
    [SerializeField] private int maxZombies = 8;
    [SerializeField] private float spawnRange = 25f;

    private readonly List<GameObject> spawnedZombies = new List<GameObject>();
    private float timer;
    private LevelConfig currentConfig;

    // Loads maxZombies and spawnInterval from LevelData for the current level.
    private void Start()
    {
        currentConfig = LevelData.Get(LevelData.CurrentLevel);
        maxZombies = currentConfig.maxZombies;
        spawnInterval = currentConfig.spawnInterval;
    }

    // Counts living zombies and triggers a new spawn whenever the timer finishes.
    private void Update()
    {
        if (zombiePrefab == null)
        {
            return;
        }

        spawnedZombies.RemoveAll(z => z == null);
        if (spawnedZombies.Count >= maxZombies)
        {
            return;
        }

        timer += Time.deltaTime;
        if (timer < spawnInterval)
        {
            return;
        }

        timer = 0f;
        TrySpawnZombie();
    }

    // Picks a random point on the NavMesh and spawns a zombie with level speed and damage.
    private void TrySpawnZombie()
    {
        Vector3 randomPos = new Vector3(
            Random.Range(-spawnRange, spawnRange),
            0f,
            Random.Range(-spawnRange, spawnRange)
        );

        if (NavMesh.SamplePosition(randomPos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            GameObject zombie = Instantiate(zombiePrefab, hit.position, Quaternion.identity);
            NavMeshAgent agent = zombie.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.speed = currentConfig.zombieSpeed;
            }

            ZombieAttack attack = zombie.GetComponent<ZombieAttack>();
            if (attack != null)
            {
                attack.SetDamage(currentConfig.zombieDamage);
            }

            spawnedZombies.Add(zombie);
        }
    }
}
