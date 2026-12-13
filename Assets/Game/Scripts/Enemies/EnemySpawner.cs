using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Спавнит врагов только в зонах вне видимой области камеры и вне луча фонарика.
/// Работает на Time.deltaTime, поэтому пауза по чтению записки его замораживает.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("Префабы врагов")]
    [SerializeField] private GameObject[] enemyPrefabs;

    [Header("Баланс")]
    [SerializeField] private float spawnInterval = 8f;
    [SerializeField] private int maxAliveEnemies = 3;
    [SerializeField] private float minDistanceToPlayer = 7f;

    [Tooltip("Отступ от края экрана: зона у самый края считается видимой")]
    [SerializeField] private float viewportMargin = 0.08f;

    [Tooltip("Максимальный радиус поиска проходимой точки на навимеше")]
    [SerializeField] private float navMeshSampleRadius = 2f;

    private float spawnTimer;
    private Camera mainCamera;
    private Transform player;
    private BaseFlashlight flashlight;
    private EnemySpawnZone[] zones;

    private void Start()
    {
        spawnTimer = spawnInterval;
        mainCamera = Camera.main;
        flashlight = FindAnyObjectByType<BaseFlashlight>();

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null)
        {
            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null) playerObject = movement.gameObject;
        }
        if (playerObject != null) player = playerObject.transform;
    }

    private void Update()
    {
        if (enemyPrefabs == null || enemyPrefabs.Length == 0) return;
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;
        spawnTimer = spawnInterval;

        if (zones == null)
            zones = FindObjectsByType<EnemySpawnZone>(FindObjectsSortMode.None);
        if (zones.Length == 0) return;

        if (CountAliveEnemies() >= maxAliveEnemies) return;

        for (int attempt = 0; attempt < zones.Length; attempt++)
        {
            EnemySpawnZone zone = zones[Random.Range(0, zones.Length)];
            if (!IsSafe(zone)) continue;

            SpawnAt(zone);
            return;
        }
    }

    private int CountAliveEnemies()
    {
        BaseEnemy[] enemies = FindObjectsByType<BaseEnemy>(FindObjectsSortMode.None);
        int count = 0;
        foreach (BaseEnemy enemy in enemies)
            if (!enemy.IsDead) count++;
        return count;
    }

    private bool IsSafe(EnemySpawnZone zone)
    {
        Vector3 point = zone.transform.position;

        if (player != null && Vector2.Distance(player.position, point) < minDistanceToPlayer)
            return false;

        if (mainCamera != null)
        {
            Vector3 viewport = mainCamera.WorldToViewportPoint(point);
            bool onScreen = viewport.z > 0f &&
                            viewport.x > viewportMargin && viewport.x < 1f - viewportMargin &&
                            viewport.y > viewportMargin && viewport.y < 1f - viewportMargin;
            if (onScreen) return false;
        }

        if (flashlight != null && flashlight.IsOn && flashlight.MainLight != null)
        {
            Light2D light = flashlight.MainLight;
            Transform lightTransform = light.transform;
            Vector2 toPoint = (Vector2)(point - lightTransform.position);
            float range = light.pointLightOuterRadius;
            float angle = light.pointLightOuterAngle;

            if (toPoint.magnitude <= range &&
                Vector2.Angle(lightTransform.up, toPoint) <= angle / 2f)
                return false;
        }

        return true;
    }

    private void SpawnAt(EnemySpawnZone zone)
    {
        Vector3 point = zone.transform.position + (Vector3)(Random.insideUnitCircle * zone.SpawnRadius);

        if (NavMesh.SamplePosition(point, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
            point = hit.position;

        GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
        Instantiate(prefab, point, Quaternion.identity);
        Debug.Log($"[EnemySpawner] Заспавнен '{prefab.name}' в зоне {zone.name}.");
    }
}
