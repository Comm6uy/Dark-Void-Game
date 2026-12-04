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
    private const string BoosterFolder = "Assets/Game/Resources/Boosters";

    private static readonly Dictionary<string, string> SpritePaths = new Dictionary<string, string>
    {
        { "hand",   "Assets/Game/Tilesets/Resourceppack/Враги/Рука/рука.png" },
        { "fist",   "Assets/Game/Tilesets/Resourceppack/Враги/Кулак/кулак.png" },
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

        surface.BuildNavMesh();
        int vertices = NavMesh.CalculateTriangulation().vertices.Length;
        Debug.Log($"[SmokeTest] Вершин навимеша: {vertices}");
        if (vertices == 0) Debug.LogError("[SmokeTest] Навимеш пустой — враги не смогут ходить по сцене.");

        CheckPrefab(HandPrefab, typeof(HandEnemy), typeof(LightDetector), typeof(Collider2D));
        CheckPrefab(FistPrefab, typeof(FistEnemy), typeof(LightDetector), typeof(NavMeshAgent));
        CheckPrefab(ShadowPrefab, typeof(ShadowEnemy), typeof(LightDetector), typeof(NavMeshAgent));
        CheckPrefab(GameManagerPrefab, typeof(GameManager), typeof(BoosterManager));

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

            if (contents.GetComponent<FistEnemy>() != null)
            {
                Serialize(contents.GetComponent<FistEnemy>(), so =>
                {
                    so.FindProperty("lightDetector").objectReferenceValue = detector;
                    so.FindProperty("fallbackMoveSpeed").floatValue = speed;
                    so.FindProperty("calmSprite").objectReferenceValue = calm;
                    if (rage != null) so.FindProperty("rageSprite").objectReferenceValue = rage;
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
