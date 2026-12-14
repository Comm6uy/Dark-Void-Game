using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Спавнит врагов только в зонах вне видимой области камеры и вне луча фонарика.
/// Для каждого типа врага есть свой лимит живых экземпляров: пока он не нарушен,
/// новые враги этого типа не появляются. Работает на Time.deltaTime, поэтому
/// пауза по чтению записки замораживает и спавнер.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Serializable]
    public class EnemySpawnEntry
    {
        [Tooltip("Префаб врага (на нём должен быть BaseEnemy)")]
        public GameObject prefab;

        [Tooltip("Сколько врагов этого типа может быть живым одновременно")]
        [Min(1)]
        public int maxAlive = 2;

        [NonSerialized] public Type enemyType;
    }

    [Header("Враги и их лимиты")]
    [SerializeField] private EnemySpawnEntry[] enemies;

    [Header("Баланс")]
    [SerializeField] private float spawnInterval = 8f;
    [SerializeField] private int maxAliveEnemies = 4;
    [SerializeField] private float minDistanceToPlayer = 7f;

    [Tooltip("Отступ от края экрана: зона у самого края считается видимой")]
    [SerializeField] private float viewportMargin = 0.08f;

    [Tooltip("Максимальный радиус поиска проходимой точки на навимеше")]
    [SerializeField] private float navMeshSampleRadius = 2f;

    private float spawnTimer;
    private Camera mainCamera;
    private Transform player;
    private BaseFlashlight flashlight;
    private EnemySpawnZone[] zones;
    private Dictionary<Type, int> aliveByType = new Dictionary<Type, int>();

    private void Start()
    {
        spawnTimer = spawnInterval;
        mainCamera = Camera.main;
        flashlight = FindAnyObjectByType<BaseFlashlight>();

        if (enemies != null)
        {
            foreach (EnemySpawnEntry entry in enemies)
            {
                if (entry.prefab == null) continue;

                BaseEnemy enemy = entry.prefab.GetComponent<BaseEnemy>();
                entry.enemyType = enemy != null ? enemy.GetType() : null;
            }
        }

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
        if (enemies == null || enemies.Length == 0) return;
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;
        spawnTimer = spawnInterval;

        if (zones == null)
            zones = FindObjectsByType<EnemySpawnZone>();
        if (zones.Length == 0) return;

        CountAliveByType(out int totalAlive);
        if (totalAlive >= maxAliveEnemies) return;

        List<EnemySpawnEntry> available = new List<EnemySpawnEntry>();
        foreach (EnemySpawnEntry entry in enemies)
        {
            if (entry.prefab == null || entry.enemyType == null) continue;

            aliveByType.TryGetValue(entry.enemyType, out int alive);
            if (alive < entry.maxAlive)
                available.Add(entry);
        }

        if (available.Count == 0) return;

        for (int attempt = 0; attempt < zones.Length; attempt++)
        {
            EnemySpawnZone zone = zones[UnityEngine.Random.Range(0, zones.Length)];
            if (!IsSafe(zone)) continue;

            EnemySpawnEntry chosen = available[UnityEngine.Random.Range(0, available.Count)];
            SpawnAt(zone, chosen);
            return;
        }
    }

    private void CountAliveByType(out int totalAlive)
    {
        aliveByType.Clear();
        totalAlive = 0;

        BaseEnemy[] aliveEnemies = FindObjectsByType<BaseEnemy>();
        foreach (BaseEnemy enemy in aliveEnemies)
        {
            if (enemy.IsDead) continue;

            Type type = enemy.GetType();
            aliveByType.TryGetValue(type, out int count);
            aliveByType[type] = count + 1;
            totalAlive++;
        }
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

    private void SpawnAt(EnemySpawnZone zone, EnemySpawnEntry entry)
    {
        Vector3 point = zone.transform.position + (Vector3)(UnityEngine.Random.insideUnitCircle * zone.SpawnRadius);

        if (NavMesh.SamplePosition(point, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
            point = hit.position;

        Instantiate(entry.prefab, point, Quaternion.identity);

        int currentAlive;
        aliveByType.TryGetValue(entry.enemyType, out currentAlive);
        Debug.Log($"[EnemySpawner] Заспавнен '{entry.prefab.name}' в зоне {zone.name} " +
                  $"({currentAlive + 1}/{entry.maxAlive}).");
    }
}
