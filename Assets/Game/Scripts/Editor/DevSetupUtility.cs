using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using NavMeshPlus.Components;

/// <summary>
/// Одноразовая настройка сцены/префабов. Вызывается из меню
/// DARK VOID/Setup Enemies And Economy или из.bat через -executeMethod.
/// </summary>
public static class DevSetupUtility
{
    private const string GameScene = "Assets/Game/Scenes/Game.unity";
    private const string GameManagerPrefab = "Assets/Game/Prefabs/GameManager.prefab";
    private const string HandPrefab = "Assets/Game/Prefabs/HandEnemy.prefab";
    private const string FistPrefab = "Assets/Game/Prefabs/FistEnemy.prefab";
    private const string ShadowPrefab = "Assets/Game/Prefabs/ShadowEnemy.prefab";
    private const string ChestPrefab = "Assets/Game/Prefabs/LootChest.prefab";
    private const string DoorPrefab = "Assets/Game/Prefabs/Door.prefab";
    private const string KeyPrefab = "Assets/Game/Prefabs/LevelKey.prefab";
    private const string NotePrefab = "Assets/Game/Prefabs/Note.prefab";
    private const string GoldChestPrefab = "Assets/Game/Prefabs/GoldChest.prefab";
    private const string BoosterFolder = "Assets/Game/Resources/Boosters";

    private static readonly Dictionary<string, string> SpritePaths = new Dictionary<string, string>
    {
        { "hand",   "Assets/Game/Tilesets/Resourceppack/Враги/Рука/рука.png" },
        { "fist",   "Assets/Game/Tilesets/Resourceppack/Враги/Кулак/1.png" },
        { "rage",   "Assets/Game/Tilesets/Resourceppack/Враги/Кулак/3.png" },
        { "shadow", "Assets/Game/Tilesets/Resourceppack/Враги/Тень/тень.png" },
        { "melon",  "Assets/Game/Tilesets/Resourceppack/watermelon.png" },
    };

    [MenuItem("DARK VOID/Setup Enemies And Economy")]
    public static void SetupAll()
    {
        EnsureSprite(SpritePaths["hand"]);
        EnsureSprite(SpritePaths["fist"]);
        EnsureSprite(SpritePaths["rage"]);
        EnsureSprite(SpritePaths["shadow"]);
        EnsureSprite(SpritePaths["melon"]);

        CreateHandPrefab();
        WireEnemyPrefab(FistPrefab, "fist", "rage", 2f);
        WireEnemyPrefab(ShadowPrefab, "shadow", null, 1.8f);
        AddBoosterManagerToGameManager();
        AddNavMeshBootstrapToScene();
        AddObstacleModifierToChest();
        CreateBoosterAssets();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[DevSetupUtility] Настройка завершена.");
    }

    [MenuItem("DARK VOID/Smoke Test")]
    public static void SmokeTest()
    {
        var scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
        NavMeshSurface surface = UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>();
        if (surface == null)
        {
            Debug.LogError("[SmokeTest] NavMeshSurface не найден!");
            return;
        }

        NavMeshBootstrap bootstrap = surface.GetComponent<NavMeshBootstrap>();
        if (bootstrap != null)
        {
            // В edit mode Awake не вызывается — подставляем ссылку вручную.
            SerializedObject bootstrapSo = new SerializedObject(bootstrap);
            bootstrapSo.FindProperty("surface").objectReferenceValue = surface;
            bootstrapSo.ApplyModifiedPropertiesWithoutUndo();
            bootstrap.Rebuild();
        }
        else surface.BuildNavMesh();

        NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
        Debug.Log($"[SmokeTest] Вершин навимеша: {tri.vertices.Length}");
        if (tri.vertices.Length == 0)
            Debug.LogError("[SmokeTest] Навимеш пустой — враги не смогут ходить по сцене.");

        Bounds navBounds = new Bounds(tri.vertices[0], Vector3.zero);
        foreach (Vector3 v in tri.vertices) navBounds.Encapsulate(v);
        Debug.Log($"[SmokeTest] Границы навимеша: {navBounds}");

        // Тайл стены на карте (4, -9) должен быть вырезан из навимеша.
        bool wallWalkable = NavMesh.SamplePosition(new Vector3(4f, -9f, 0f), out _, 0.1f, NavMesh.AllAreas);
        Debug.Log($"[SmokeTest] Стена (4,-9) проходима: {wallWalkable}");
        if (wallWalkable) Debug.LogError("[SmokeTest] Стена НЕ вырезана из навимеша — враги пройдут сквозь неё.");

        foreach (BaseEnemy enemy in UnityEngine.Object.FindObjectsByType<BaseEnemy>(FindObjectsSortMode.None))
        {
            bool near = NavMesh.SamplePosition(enemy.transform.position, out _, 5f, NavMesh.AllAreas);
            Debug.Log($"[SmokeTest] Враг '{enemy.name}' в зоне навимеша: {near}");
            if (!near) Debug.LogError($"[SmokeTest] Враг '{enemy.name}' вне навимеша — будет стоять.");
        }

        CheckPrefab(HandPrefab, typeof(HandEnemy), typeof(LightDetector), typeof(Collider2D));
        CheckPrefab(FistPrefab, typeof(FistEnemy), typeof(LightDetector), typeof(NavMeshAgent));
        CheckPrefab(ShadowPrefab, typeof(ShadowEnemy), typeof(LightDetector), typeof(NavMeshAgent));
        CheckPrefab(GameManagerPrefab, typeof(GameManager), typeof(BoosterManager));
        CheckPrefab(DoorPrefab, typeof(DoorInteractable), typeof(Collider2D), typeof(NavMeshModifier));
        CheckPrefab(KeyPrefab, typeof(LevelKey), typeof(Collider2D));
        CheckPrefab(NotePrefab, typeof(NoteInteractable), typeof(Collider2D));
        CheckPrefab(GoldChestPrefab, typeof(GoldChest), typeof(Collider2D), typeof(NavMeshModifier));

        GameObject chest = AssetDatabase.LoadAssetAtPath<GameObject>(ChestPrefab);
        NavMeshModifier chestModifier = chest != null ? chest.GetComponent<NavMeshModifier>() : null;
        if (chestModifier == null || !chestModifier.overrideArea || chestModifier.area != 1)
            Debug.LogError("[SmokeTest] Сундук не помечен как Not Walkable.");
        else
            Debug.Log("[SmokeTest] Сундук — препятствие навимеша.");

        BaseBooster[] boosters = Resources.LoadAll<BaseBooster>("Boosters");
        Debug.Log($"[SmokeTest] Бустеров в Resources: {boosters.Length}");
        if (boosters.Length == 0) Debug.LogError("[SmokeTest] Бустеры не загружаются из Resources/Boosters.");
    }

    private static void CheckPrefab(string path, params Type[] components)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogError($"[SmokeTest] Нет префаба {path}");
            return;
        }

        foreach (Type type in components)
        {
            if (prefab.GetComponent(type) == null)
                Debug.LogError($"[SmokeTest] В {path}нет компонента {type.Name}");
        }
    }

    private static void CreateHandPrefab()
    {
        Sprite sprite = LoadSprite("hand");
        if (sprite == null)
        {
            Debug.LogWarning("[DevSetupUtility] Спрайт Руки не найден — префаб не создан.");
            return;
        }

        GameObject go = new GameObject("HandEnemy");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 5;

        BoxCollider2D collider = go.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(0.8f, 0.8f);

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        LightDetector detector = go.AddComponent<LightDetector>();
        HandEnemy hand = go.AddComponent<HandEnemy>();

        Serialize(detector, so => so.FindProperty("wallMask").intValue = LayerMask.GetMask("Wall"));
        Serialize(hand, so =>
        {
            so.FindProperty("lightDetector").objectReferenceValue = detector;
            so.FindProperty("fallbackMoveSpeed").floatValue = 2.5f;
        });

        PrefabUtility.SaveAsPrefabAsset(go, HandPrefab);
        UnityEngine.Object.DestroyImmediate(go);
        Debug.Log("[DevSetupUtility] Создан HandEnemy.prefab (в сцену не добавляем — спавн позже).");
    }

    private static void WireEnemyPrefab(string path, string spriteKey, string rageKey, float speed)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogWarning($"[DevSetupUtility] Префаб {path} не найден.");
            return;
        }

        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            LightDetector detector = contents.GetComponent<LightDetector>();
            if (detector == null) detector = contents.AddComponent<LightDetector>();

            Sprite calm = LoadSprite(spriteKey);
            Sprite rage = rageKey != null ? LoadSprite(rageKey) : null;

            Serialize(detector, so => so.FindProperty("wallMask").intValue = LayerMask.GetMask("Wall"));

            // Агент включается кодом после печки навимеша — иначе Unity ругается при загрузке сцены.
            NavMeshAgent navAgent = contents.GetComponent<NavMeshAgent>();
            if (navAgent != null)
                Serialize(navAgent, so => so.FindProperty("m_Enabled").boolValue = false);

            if (contents.GetComponent<FistEnemy>() != null)
            {
                Serialize(contents.GetComponent<FistEnemy>(), so =>
                {
                    so.FindProperty("lightDetector").objectReferenceValue = detector;
                    so.FindProperty("fallbackMoveSpeed").floatValue = speed;
                    so.FindProperty("calmSprite").objectReferenceValue = calm;
                    if (rage != null) so.FindProperty("rageSprite").objectReferenceValue = rage;
                    so.FindProperty("maxHealth").intValue = 2;
                    so.FindProperty("damageExposureTime").floatValue = 0.7f;
                    so.FindProperty("minStunDuration").floatValue = 4f;
                    so.FindProperty("maxStunDuration").floatValue = 10f;
                    so.FindProperty("enrageGraceTime").floatValue = 0.4f;
                });
            }

            if (contents.GetComponent<ShadowEnemy>() != null)
            {
                Serialize(contents.GetComponent<ShadowEnemy>(), so =>
                {
                    so.FindProperty("lightDetector").objectReferenceValue = detector;
                    so.FindProperty("fallbackMoveSpeed").floatValue = speed;
                });
            }

            PrefabUtility.SaveAsPrefabAsset(contents, path);
            Debug.Log($"[DevSetupUtility] Обновлён префаб {path}.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static void AddBoosterManagerToGameManager()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameManagerPrefab);
        if (prefab == null)
        {
            Debug.LogWarning($"[DevSetupUtility] {GameManagerPrefab} не найден.");
            return;
        }

        GameObject contents = PrefabUtility.LoadPrefabContents(GameManagerPrefab);
        try
        {
            if (contents.GetComponent<BoosterManager>() == null)
            {
                contents.AddComponent<BoosterManager>();
                PrefabUtility.SaveAsPrefabAsset(contents, GameManagerPrefab);
                Debug.Log("[DevSetupUtility] BoosterManager добавлен на GameManager.prefab.");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    [MenuItem("DARK VOID/Setup Chest Obstacle")]
    public static void AddObstacleModifierToChest()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChestPrefab);
        if (prefab == null)
        {
            Debug.LogWarning($"[DevSetupUtility] {ChestPrefab} не найден.");
            return;
        }

        GameObject contents = PrefabUtility.LoadPrefabContents(ChestPrefab);
        try
        {
            NavMeshModifier modifier = contents.GetComponent<NavMeshModifier>();
            if (modifier == null) modifier = contents.AddComponent<NavMeshModifier>();

            modifier.overrideArea = true;
            modifier.area = 1; // Not Walkable — сундук blocking для навимеша
            modifier.ignoreFromBuild = false;
            EditorUtility.SetDirty(modifier);

            PrefabUtility.SaveAsPrefabAsset(contents, ChestPrefab);
            Debug.Log("[DevSetupUtility] Сундук помечен как препятствие навимеша.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static void AddNavMeshBootstrapToScene()
    {
        var scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
        NavMeshSurface surface = UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>();

        if (surface == null)
        {
            Debug.LogWarning("[DevSetupUtility] NavMeshSurface на сцене не найден.");
            return;
        }

        if (surface.GetComponent<NavMeshBootstrap>() == null)
        {
            surface.gameObject.AddComponent<NavMeshBootstrap>();
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[DevSetupUtility] NavMeshBootstrap добавлен на NavMeshSurface.");
        }
    }

    private static void CreateBoosterAssets()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Game/Resources"))
            AssetDatabase.CreateFolder("Assets/Game", "Resources");
        if (!AssetDatabase.IsValidFolder(BoosterFolder))
            AssetDatabase.CreateFolder("Assets/Game/Resources", "Boosters");

        Sprite icon = LoadSprite("melon");

        CreateBooster<EnergyBooster>(
            "EnergyBooster", "energy", "Безлимитная энергия", 150, 3,
            icon, "Фонарь не расходует заряд N секунд");

        CreateBooster<TimeBooster>(
            "TimeBooster", "time", "Дополнительное время", 120, 3,
            icon, "Добавляет 30 секунд к уровню");

        CreateBooster<MoneyBooster>(
            "MoneyBooster", "money", "Удвоение монет", 200, 3,
            icon, "Монеты за уровень ×2");
    }

    private static void CreateBooster<T>(
        string fileName, string id, string name, int price, int sessions,
        Sprite icon, string description) where T : BaseBooster
    {
        string path = BoosterFolder + "/" + fileName + ".asset";
        T booster = AssetDatabase.LoadAssetAtPath<T>(path);
        if (booster == null)
        {
            booster = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(booster, path);
        }

        Serialize(booster, so =>
        {
            so.FindProperty("boosterName").stringValue = name;
            so.FindProperty("boosterId").stringValue = id;
            so.FindProperty("price").intValue = price;
            so.FindProperty("sessions").intValue = sessions;
            so.FindProperty("icon").objectReferenceValue = icon;
            so.FindProperty("description").stringValue = description;
        });

        if (booster is MoneyBooster money)
            money.multiplier = 2f;

        EditorUtility.SetDirty(booster);
    }

    private static void Serialize(UnityEngine.Object target, Action<SerializedObject> action)
    {
        SerializedObject so = new SerializedObject(target);
        action(so);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Sprite LoadSprite(string key)
    {
        string path = SpritePaths[key];
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void EnsureSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;

        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
            Debug.Log($"[DevSetupUtility] Импортер переведён в Sprite: {path}");
        }
    }
}
