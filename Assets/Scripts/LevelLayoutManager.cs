// Activates the current level's obstacle layout, places actors, and rebuilds the NavMesh.
// Used in Level01 to run all 5 levels inside one scene.
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

public class LevelLayoutManager : MonoBehaviour
{
    [Header("Layout Groups (0 = L1 .. 4 = L5)")]
    [SerializeField] private GameObject[] layoutGroups = new GameObject[5];

    [Header("Scene References")]
    [SerializeField] private NavMeshSurface navMeshSurface;
    [SerializeField] private GameObject zombiePrefab;

    private int activeLevel = 1;

    private static readonly Vector3[] PlayerSpawns =
    {
        new Vector3(0f, 0.5f, -18f),    // L1
        new Vector3(-18f, 0.5f, -18f),  // L2
        new Vector3(0f, 0.5f, -20f),    // L3
        new Vector3(-19f, 0.5f, -19f),  // L4
        new Vector3(-20f, 0.5f, 0f)     // L5
    };

    private static readonly Vector3[] GatePositions =
    {
        new Vector3(0f, 0f, 20f),       // L1
        new Vector3(18f, 0f, 18f),      // L2
        new Vector3(0f, 0f, 21f),       // L3
        new Vector3(19f, 0f, 19f),      // L4
        new Vector3(20f, 0f, 0f)        // L5
    };

    private static readonly Vector3[] HeartPositions =
    {
        new Vector3(-5f, 1.0f, 0f),     // L1
        new Vector3(0f, 1.0f, 0f),      // L2
        new Vector3(4f, 1.0f, 0f),      // L3
        new Vector3(-2f, 1.0f, 16f),    // L4
        new Vector3(0f, 1.0f, -16f)     // L5
    };

    private static readonly Vector3[][] CoinPositions =
    {
        // L1
        new[]
        {
            new Vector3(0f, 1.0f, 0f),
            new Vector3(-13f, 1.0f, 4f),
            new Vector3(5.5f, 1.0f, -2f),
            new Vector3(-6f, 1.0f, 14f),
            new Vector3(5f, 1.0f, -15f)
        },
        // L2
        new[]
        {
            new Vector3(-14f, 1.0f, 17f),
            new Vector3(14f, 1.0f, -17f),
            new Vector3(0f, 1.0f, 12f),
            new Vector3(0f, 1.0f, -12f),
            new Vector3(19f, 1.0f, 2f)
        },
        // L3
        new[]
        {
            new Vector3(-14f, 1.0f, -11f),
            new Vector3(4f, 1.0f, -12f),
            new Vector3(-14f, 1.0f, 12f),
            new Vector3(14f, 1.0f, 12f),
            new Vector3(0f, 1.0f, 2f)
        },
        // L4
        new[]
        {
            new Vector3(-18f, 1.0f, 2f),
            new Vector3(0f, 1.0f, -14f),
            new Vector3(17f, 1.0f, -2f),
            new Vector3(2f, 1.0f, 16f),
            new Vector3(-14f, 1.0f, 0f)
        },
        // L5
        new[]
        {
            new Vector3(-10f, 1.0f, 14f),
            new Vector3(0f, 2.2f, 14f),
            new Vector3(10f, 1.0f, -15f),
            new Vector3(-10f, 1.0f, -14f),
            new Vector3(10f, 1.0f, 14f)
        }
    };

    // Selects the active layout, repositions actors, and rebuilds the NavMesh from colliders.
    private void Awake()
    {
        activeLevel = Mathf.Clamp(LevelData.CurrentLevel, 1, 5);
        int idx = activeLevel - 1;

        for (int i = 0; i < layoutGroups.Length; i++)
        {
            if (layoutGroups[i] != null)
            {
                layoutGroups[i].SetActive(i == idx);
            }
        }

        RepositionSceneActors(idx);

        if (navMeshSurface == null)
        {
            navMeshSurface = FindFirstObjectByType<NavMeshSurface>();
        }

        if (navMeshSurface != null)
        {
            navMeshSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            navMeshSurface.BuildNavMesh();
        }
    }

    // Spawns extra tough or fast zombies for Levels 4 and 5.
    private void Start()
    {
        if (zombiePrefab == null)
        {
            return;
        }

        if (activeLevel == 4)
        {
            // L4 extras: tough zombies (bigger, 5 hits)
            SpawnSpecialZombie(new Vector3(-6f, 0f, 6f), 1.32f, 5, 3.4f, 14);
            SpawnSpecialZombie(new Vector3(8f, 0f, -6f), 1.32f, 5, 3.4f, 14);
            SpawnSpecialZombie(new Vector3(10f, 0f, 10f), 1.32f, 5, 3.4f, 14);
        }
        else if (activeLevel == 5)
        {
            // L5 extras: tough zombies + fast runners
            SpawnSpecialZombie(new Vector3(-4f, 0f, 8f), 1.32f, 5, 3.7f, 16);
            SpawnSpecialZombie(new Vector3(6f, 0f, -8f), 1.32f, 5, 3.7f, 16);
            SpawnSpecialZombie(new Vector3(0f, 0f, 6f), 0.96f, 3, 5.4f, 16);
            SpawnSpecialZombie(new Vector3(12f, 0f, 6f), 0.96f, 3, 5.4f, 16);
        }
    }

    // Moves the Player, ExitGate, Heart, and 5 Coins to the current level's positions.
    private void RepositionSceneActors(int idx)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = PlayerSpawns[idx];
            if (cc != null) cc.enabled = true;
        }

        ExitGate gate = FindFirstObjectByType<ExitGate>();
        if (gate != null)
        {
            Vector3 gPos = gate.transform.position;
            gate.transform.position = new Vector3(GatePositions[idx].x, gPos.y, GatePositions[idx].z);
        }

        MedkitPickup[] hearts = FindObjectsByType<MedkitPickup>(FindObjectsSortMode.None);
        if (hearts.Length > 0 && hearts[0] != null)
        {
            hearts[0].transform.position = HeartPositions[idx];
        }

        SupplyPickup[] coins = FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None);
        Vector3[] targets = CoinPositions[idx];
        for (int i = 0; i < coins.Length && i < targets.Length; i++)
        {
            if (coins[i] != null)
            {
                coins[i].transform.position = targets[i];
            }
        }
    }

    // Spawns a custom-scaled zombie on the NavMesh with custom hits, speed, and damage.
    private void SpawnSpecialZombie(Vector3 desiredPos, float scale, int hits, float speed, int damage)
    {
        if (!NavMesh.SamplePosition(desiredPos, out NavMeshHit hit, 8f, NavMesh.AllAreas))
        {
            return;
        }

        GameObject zombie = Instantiate(zombiePrefab, hit.position, Quaternion.identity);
        zombie.transform.localScale = Vector3.one * scale;

        ZombieHealth health = zombie.GetComponent<ZombieHealth>();
        if (health != null)
        {
            health.SetMaxHits(hits);
        }

        NavMeshAgent agent = zombie.GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.speed = speed;
        }

        ZombieAttack attack = zombie.GetComponent<ZombieAttack>();
        if (attack != null)
        {
            attack.SetDamage(damage);
        }
    }
}
