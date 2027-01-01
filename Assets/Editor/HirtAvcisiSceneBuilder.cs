using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HirtAvcisi.Editor
{
    public static class HirtAvcisiSceneBuilder
    {
        private static Font defaultFont;

        [MenuItem("Hirt Avcisi/Build Scene & Prefabs")]
        public static void BuildScene()
        {
            defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (defaultFont == null)
                defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            EnsureDir("Assets/Prefabs");
            EnsureDir("Assets/Scenes");

            // 1. Prefabs from Meshy + Blender FBX
            GameObject swingVfx = CreateVfxPrefab("SwingVfx", "Assets/Textures/swing.png", 1.8f);
            GameObject impactVfx = CreateVfxPrefab("ImpactVfx", "Assets/Textures/impact.png", 1.6f);
            GameObject coinPrefab = CreateCoinPrefab();
            GameObject allyPrefab = CreateAllyPrefab();
            GameObject gruntPrefab = CreateEnemyPrefab("HirtGrunt", "Assets/Models/MeshyHirt.fbx", EnemyType.Grunt, 0.55f, 1.8f, 1.0f);
            GameObject runnerPrefab = CreateEnemyPrefab("HirtRunner", "Assets/Models/MeshyHirt.fbx", EnemyType.Runner, 0.50f, 1.7f, 0.92f);
            GameObject bossPrefab = CreateEnemyPrefab("HirtBoss", "Assets/Models/MeshyHirt.fbx", EnemyType.Boss, 1.05f, 3.3f, 1.85f);

            // 2. Scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.30f, 0.32f, 0.40f);
            GameObject lightGo = new GameObject("Directional Light");
            Light dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.3f;
            dirLight.color = new Color(1f, 0.96f, 0.90f);
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            BuildArena();
            GameObject arenaMap = GameObject.Find("Arena");
            GameObject streetMap = BuildStreet();
            GameObject worldMap = BuildWorld();

            // Player (First-Person Hırt Savar)
            GameObject playerGo = new GameObject("Player");
            playerGo.tag = "Player";
            CapsuleCollider pCol = playerGo.AddComponent<CapsuleCollider>();
            pCol.center = new Vector3(0f, 1.0f, 0f);
            pCol.radius = 0.5f;
            pCol.height = 2.0f;
            Rigidbody pRb = playerGo.AddComponent<Rigidbody>();
            pRb.isKinematic = true;
            PlayerController playerCtrl = playerGo.AddComponent<PlayerController>();
            playerCtrl.swingVfxPrefab = swingVfx;
            playerCtrl.impactVfxPrefab = impactVfx;
            playerCtrl.allyPrefab = allyPrefab;

            // FPS Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(playerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.backgroundColor = new Color(0.06f, 0.07f, 0.11f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 72f;
            camGo.AddComponent<AudioListener>();
            playerCtrl.cameraTransform = camGo.transform;

            // FPS Testere ViewModel
            GameObject weaponGo = InstantiateModel("Testere", "Assets/Models/Testere.fbx");
            weaponGo.transform.SetParent(camGo.transform, false);
            weaponGo.transform.localPosition = new Vector3(0.35f, -0.30f, 0.60f);
            weaponGo.transform.localRotation = Quaternion.identity;
            playerCtrl.weaponViewModel = weaponGo.transform;

            // Game Systems
            GameObject sysGo = new GameObject("GameSystems");
            WaveSpawner spawner = sysGo.AddComponent<WaveSpawner>();
            spawner.gruntPrefab = gruntPrefab;
            spawner.runnerPrefab = runnerPrefab;
            spawner.bossPrefab = bossPrefab;
            spawner.goldCoinPrefab = coinPrefab;

            GameManager gm = sysGo.AddComponent<GameManager>();
            gm.player = playerCtrl;
            gm.waveSpawner = spawner;

            BuildPlayStoreUI(gm);

            MapSwitcher maps = sysGo.AddComponent<MapSwitcher>();
            maps.arena = arenaMap;
            maps.street = streetMap;
            maps.world = worldMap;
            maps.buildings = worldMap.transform.Find("Buildings");
            maps.player = playerCtrl;
            maps.spawner = spawner;
            maps.button = CreateButton(gm.startButton.transform.parent, "BtnMap", "HARİTA: ARENA", new Vector2(0, -194), new Vector2(340, 36), new Color(0.45f, 0.30f, 0.65f), out maps.label);

            string scenePath = "Assets/Scenes/MainArena.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("HirtAvcisi3D: Play-Store UI & Scene built successfully!");
        }

        [MenuItem("Hirt Avcisi/Build Scene & Windows Exe")]
        public static void BuildSceneAndExe()
        {
            BuildScene();

            string buildDir = "Builds/Windows";
            Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "HirtAvcisi3D.exe");

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/MainArena.unity" },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log($"HirtAvcisi3D: Windows build succeeded! Size: {report.summary.totalSize} bytes at {exePath}");
            }
            else
            {
                Debug.LogError($"HirtAvcisi3D: Windows build failed with {report.summary.totalErrors} errors.");
                EditorApplication.Exit(1);
            }
        }

        private static GameObject InstantiateModel(string name, string fbxPath)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            GameObject go = asset != null ? (GameObject)PrefabUtility.InstantiatePrefab(asset) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            return go;
        }

        // Bos bir kok obje: oyun kodu bunu dondurur, modelin import acisi child'da korunur.
        private static GameObject CreateUprightRoot(string name, string fbxPath)
        {
            GameObject root = new GameObject(name);
            GameObject model = InstantiateModel(name + "Model", fbxPath);
            model.transform.SetParent(root.transform, false);
            return root;
        }

        private static GameObject CreateAllyPrefab()
        {
            GameObject go = CreateUprightRoot("HirtSavarAlly", "Assets/Models/HirtSavar.fbx");
            GameObject saw = InstantiateModel("Testere", "Assets/Models/Testere.fbx");
            saw.transform.SetParent(go.transform, false);
            saw.transform.localPosition = new Vector3(0.40f, 1.0f, 0.55f);
            saw.transform.localRotation = Quaternion.identity;
            saw.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
            go.AddComponent<AllyController>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/HirtSavarAlly.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateVfxPrefab(string name, string texturePath, float scale)
        {
            GameObject root = new GameObject(name);
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "SpriteQuad";
            quad.transform.SetParent(root.transform, false);
            quad.transform.localScale = new Vector3(scale, scale, scale);
            Object.DestroyImmediate(quad.GetComponent<Collider>());

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            Material mat = new Material(shader);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex != null) mat.mainTexture = tex;
            AssetDatabase.CreateAsset(mat, $"Assets/Prefabs/{name}Mat.mat");
            quad.GetComponent<Renderer>().sharedMaterial = mat;

            root.AddComponent<SpriteAtlasVfx>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"Assets/Prefabs/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateCoinPrefab()
        {
            GameObject go = InstantiateModel("GoldCoin", "Assets/Models/GoldCoin.fbx");
            go.AddComponent<GoldCoin>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/GoldCoin.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateEnemyPrefab(string name, string fbxPath, EnemyType type, float radius, float height, float scale)
        {
            GameObject go = CreateUprightRoot(name, fbxPath);
            go.transform.localScale = new Vector3(scale, scale, scale);

            GameObject knife = InstantiateModel("Bicak", "Assets/Models/Bicak.fbx");
            knife.transform.SetParent(go.transform, false);
            knife.transform.localPosition = new Vector3(0.35f, 0.95f, 0.42f);
            knife.transform.localRotation = Quaternion.Euler(15f, 0f, -15f);
            knife.transform.localScale = new Vector3(1.25f, 1.25f, 1.25f);

            CapsuleCollider col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, height * 0.5f / scale, 0f);
            col.radius = radius / scale;
            col.height = height / scale;
            EnemyController ctrl = go.AddComponent<EnemyController>();
            ctrl.enemyType = type;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, $"Assets/Prefabs/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void BuildArena()
        {
            GameObject arenaRoot = new GameObject("Arena");

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(arenaRoot.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(50f, 1f, 50f);
            var floorMat = new Material(Shader.Find("Standard"));
            floorMat.color = new Color(0.13f, 0.15f, 0.20f);
            AssetDatabase.CreateAsset(floorMat, "Assets/Prefabs/FloorMat.mat");
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            var wallMat = new Material(Shader.Find("Standard"));
            wallMat.color = new Color(0.95f, 0.35f, 0.08f);
            wallMat.EnableKeyword("_EMISSION");
            wallMat.SetColor("_EmissionColor", new Color(0.9f, 0.25f, 0.05f));
            AssetDatabase.CreateAsset(wallMat, "Assets/Prefabs/WallMat.mat");

            Vector3[] wallPositions = {
                new Vector3(0, 0.4f, 24.7f), new Vector3(0, 0.4f, -24.7f),
                new Vector3(24.7f, 0.4f, 0), new Vector3(-24.7f, 0.4f, 0)
            };
            Vector3[] wallScales = {
                new Vector3(50f, 0.8f, 0.6f), new Vector3(50f, 0.8f, 0.6f),
                new Vector3(0.6f, 0.8f, 50f), new Vector3(0.6f, 0.8f, 50f)
            };

            for (int i = 0; i < 4; i++)
            {
                GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cube);
                w.name = $"Border_{i}";
                w.transform.SetParent(arenaRoot.transform);
                w.transform.position = wallPositions[i];
                w.transform.localScale = wallScales[i];
                w.GetComponent<Renderer>().sharedMaterial = wallMat;
            }

            Vector3[] pillarSpots = {
                new Vector3(9, 0, 9), new Vector3(-9, 0, 9),
                new Vector3(9, 0, -9), new Vector3(-9, 0, -9),
                new Vector3(16, 0, 0), new Vector3(-16, 0, 0),
                new Vector3(0, 0, 16), new Vector3(0, 0, -16)
            };
            for (int i = 0; i < pillarSpots.Length; i++)
            {
                GameObject p = InstantiateModel($"Pillar_{i}", "Assets/Models/ArenaPillar.fbx");
                p.transform.SetParent(arenaRoot.transform);
                p.transform.position = pillarSpots[i];
                BoxCollider bc = p.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 1.3f, 0f);
                bc.size = new Vector3(1.4f, 2.6f, 1.4f);
            }

            Vector3[] lampSpots = {
                new Vector3(18, 0, 18), new Vector3(-18, 0, 18),
                new Vector3(18, 0, -18), new Vector3(-18, 0, -18)
            };
            for (int i = 0; i < lampSpots.Length; i++)
            {
                GameObject lamp = InstantiateModel($"StreetLamp_{i}", "Assets/Models/StreetLamp.fbx");
                lamp.transform.SetParent(arenaRoot.transform);
                lamp.transform.position = lampSpots[i];
                lamp.transform.LookAt(Vector3.zero);
            }

            Vector3[] crateSpots = {
                new Vector3(6, 0, 13), new Vector3(-6, 0, -13),
                new Vector3(13, 0, -6), new Vector3(-13, 0, 6)
            };
            for (int i = 0; i < crateSpots.Length; i++)
            {
                GameObject crate = InstantiateModel($"Crate_{i}", "Assets/Models/CrateProp.fbx");
                crate.transform.SetParent(arenaRoot.transform);
                crate.transform.position = crateSpots[i];
                BoxCollider bc = crate.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.6f, 0f);
                bc.size = new Vector3(1.2f, 1.2f, 1.2f);
            }
        }

        // Mahalle sokagi: oynanis alani arena ile ayni (50x50), evler dusman dogma cemberinin disinda.
        private static GameObject BuildStreet()
        {
            Transform root = new GameObject("Street").transform;
            Material asphalt = Mat("Asphalt", new Color(0.16f, 0.16f, 0.17f));
            Material sidewalk = Mat("Sidewalk", new Color(0.48f, 0.46f, 0.43f));
            Material line = Mat("RoadLine", new Color(0.9f, 0.85f, 0.4f));
            Material dark = Mat("DarkGlass", new Color(0.08f, 0.12f, 0.18f));
            Material[] paint = {
                Mat("HouseRed", new Color(0.62f, 0.28f, 0.22f)),
                Mat("HouseYellow", new Color(0.78f, 0.62f, 0.30f)),
                Mat("HouseBlue", new Color(0.28f, 0.44f, 0.60f)),
                Mat("HouseGreen", new Color(0.35f, 0.52f, 0.36f))
            };

            Box(root, new Vector3(0f, -0.5f, 0f), new Vector3(62f, 1f, 62f), asphalt);
            foreach (float x in new[] { -17f, 17f })
                Box(root, new Vector3(x, 0.005f, 0f), new Vector3(16f, 0.01f, 50f), sidewalk);
            for (int z = -21; z <= 21; z += 6)
                Box(root, new Vector3(0f, 0.01f, z), new Vector3(0.3f, 0.01f, 3f), line);

            // Dort kenarda apartmanlar
            for (int side = 0; side < 4; side++)
            {
                Transform row = new GameObject("Row_" + side).transform;
                row.SetParent(root, false);
                for (int i = 0; i < 6; i++)
                {
                    float h = 5f + (i * 7 + side * 3) % 5;
                    float x = -22.5f + i * 9f;
                    Box(row, new Vector3(x, h * 0.5f, 28f), new Vector3(8.6f, h, 5f), paint[(i + side) % 4]);
                    Box(row, new Vector3(x, 1.1f, 25.45f), new Vector3(1.4f, 2.2f, 0.1f), dark);
                    for (float y = 3.4f; y < h - 0.5f; y += 2f)
                    {
                        Box(row, new Vector3(x - 2.2f, y, 25.45f), new Vector3(1.6f, 1.1f, 0.1f), dark);
                        Box(row, new Vector3(x + 2.2f, y, 25.45f), new Vector3(1.6f, 1.1f, 0.1f), dark);
                    }
                }
                row.rotation = Quaternion.Euler(0f, side * 90f, 0f);
            }

            // Park etmis arabalar
            Vector3[] cars = { new Vector3(-7.5f, 0f, 10f), new Vector3(7.5f, 0f, 3f), new Vector3(-7.5f, 0f, -9f), new Vector3(7.5f, 0f, -14f) };
            for (int i = 0; i < cars.Length; i++)
            {
                Box(root, cars[i] + Vector3.up * 0.65f, new Vector3(2f, 0.7f, 4.2f), paint[i]);
                Box(root, cars[i] + Vector3.up * 1.3f, new Vector3(1.8f, 0.6f, 2.2f), dark);
                foreach (float wx in new[] { -1f, 1f })
                    foreach (float wz in new[] { -1.4f, 1.4f })
                        Box(root, cars[i] + new Vector3(wx, 0.35f, wz), new Vector3(0.25f, 0.7f, 0.7f), dark);
            }

            foreach (float x in new[] { -10f, 10f })
                foreach (float z in new[] { -18f, 0f, 18f })
                {
                    GameObject lamp = InstantiateModel("Lamp", "Assets/Models/StreetLamp.fbx");
                    lamp.transform.SetParent(root, false);
                    lamp.transform.localPosition = new Vector3(x, 0f, z);
                }

            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        // Acik dunya: 200x200 sehir, 40 m'de bir yol. Orta blok meydan.
        private static GameObject BuildWorld()
        {
            Transform root = new GameObject("World").transform;
            Transform buildings = new GameObject("Buildings").transform;
            buildings.SetParent(root, false);

            Material road = Mat("WorldRoad", new Color(0.15f, 0.15f, 0.16f));
            Material ground = Mat("WorldGround", new Color(0.46f, 0.44f, 0.41f));
            Material grass = Mat("Grass", new Color(0.27f, 0.45f, 0.22f));
            Material trunk = Mat("Trunk", new Color(0.35f, 0.23f, 0.14f));
            Material glass = Mat("WorldGlass", new Color(0.08f, 0.12f, 0.18f));
            Material[] paint = {
                Mat("BlockRed", new Color(0.62f, 0.28f, 0.22f)),
                Mat("BlockYellow", new Color(0.78f, 0.62f, 0.30f)),
                Mat("BlockBlue", new Color(0.28f, 0.44f, 0.60f)),
                Mat("BlockGray", new Color(0.55f, 0.55f, 0.58f))
            };

            Box(root, new Vector3(0f, -0.5f, 0f), new Vector3(204f, 1f, 204f), road);

            for (int bx = -2; bx <= 2; bx++)
                for (int bz = -2; bz <= 2; bz++)
                {
                    Vector3 c = new Vector3(bx * 40f, 0f, bz * 40f);
                    bool park = (bx == 0 && bz == 0) || (bx + bz * 2 + 10) % 5 == 0;
                    Box(root, c + Vector3.up * 0.005f, new Vector3(32f, 0.01f, 32f), park ? grass : ground);

                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 p = c + new Vector3(i % 2 == 0 ? -9f : 9f, 0f, i < 2 ? -9f : 9f);
                        if (park)
                        {
                            Box(root, p + Vector3.up * 1.2f, new Vector3(0.6f, 2.4f, 0.6f), trunk);
                            Box(root, p + Vector3.up * 3.5f, new Vector3(3f, 2.4f, 3f), grass);
                            continue;
                        }
                        float h = 6f + Mathf.Abs(bx * 7 + bz * 5 + i * 3) % 11;
                        Box(buildings, p + Vector3.up * (h * 0.5f), new Vector3(10f, h, 10f), paint[Mathf.Abs(bx + bz + i) % 4]);
                        for (float y = 2.5f; y < h - 1f; y += 3f)
                            Box(root, p + Vector3.up * y, new Vector3(10.1f, 1.1f, 10.1f), glass);
                    }
                }

            foreach (float x in new[] { -60f, -20f, 20f, 60f })
                foreach (float z in new[] { -60f, -20f, 20f, 60f })
                {
                    GameObject lamp = InstantiateModel("Lamp", "Assets/Models/StreetLamp.fbx");
                    lamp.transform.SetParent(root, false);
                    lamp.transform.localPosition = new Vector3(x + 4.5f, 0f, z + 4.5f);
                }

            // Sehrin siniri
            foreach (float e in new[] { -101f, 101f })
            {
                Box(root, new Vector3(e, 1.5f, 0f), new Vector3(2f, 3f, 204f), ground);
                Box(root, new Vector3(0f, 1.5f, e), new Vector3(204f, 3f, 2f), ground);
            }

            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        private static Material Mat(string name, Color color)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = color;
            AssetDatabase.CreateAsset(m, $"Assets/Prefabs/{name}Mat.mat");
            return m;
        }

        private static void Box(Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void BuildPlayStoreUI(GameManager gm)
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            GameObject canvasGo = new GameObject("Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            canvasGo.AddComponent<GraphicRaycaster>();

            // 1. MENU PANEL (Play Store Action Game Style)
            GameObject menu = CreatePanel(canvasGo.transform, "MenuPanel", new Color(0.05f, 0.06f, 0.11f, 0.92f));
            gm.menuPanel = menu;

            // Top Bar Badges
            var topBar = CreateBox(menu.transform, "TopBar", new Vector2(0, -24), new Vector2(720, 48), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Color(0.11f, 0.13f, 0.20f, 0.95f));
            gm.menuHighScoreText = CreateTextAnchored(topBar.transform, "HighScore", "REKOR: 0  •  DALGA: 1", 20, new Vector2(20, 0), new Vector2(420, 48), new Vector2(0, 0.5f), new Color(0.4f, 0.9f, 1f), TextAnchor.MiddleLeft);
            gm.menuGoldText = CreateTextAnchored(topBar.transform, "MenuGold", "ALTIN: 0", 22, new Vector2(-20, 0), new Vector2(240, 48), new Vector2(1, 0.5f), new Color(1f, 0.85f, 0.2f), TextAnchor.MiddleRight);

            // Center Hero Card
            var heroCard = CreateBox(menu.transform, "HeroCard", new Vector2(0, 20), new Vector2(680, 430), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(0.09f, 0.11f, 0.18f, 0.96f));
            heroCard.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            CreateText(heroCard.transform, "Badge", "TESTERE FPS AKSİYON", 16, new Vector2(0, 175), new Vector2(280, 30), new Color(1f, 0.45f, 0.12f), TextAnchor.MiddleCenter);
            CreateText(heroCard.transform, "Title", "HIRT SAVAR 3D", 54, new Vector2(0, 125), new Vector2(640, 72), new Color(1f, 0.82f, 0.15f), TextAnchor.MiddleCenter);

            // 3 Skill Preview Cards in Menu
            CreateMenuSkillBadge(heroCard.transform, "[Q] 360° TESTERE", "Etrafındaki tüm Hırtları biç", new Vector2(-205, 35), new Color(0.85f, 0.35f, 0.10f));
            CreateMenuSkillBadge(heroCard.transform, "[E] DELİRMİŞ MOD", "6 sn 2x Hasar & 1.5x Hız", new Vector2(0, 35), new Color(0.85f, 0.12f, 0.30f));
            CreateMenuSkillBadge(heroCard.transform, "[C] YARDIMCI ÇAĞIR", "18 sn Hırt Savar Dostu", new Vector2(205, 35), new Color(0.15f, 0.62f, 0.88f));

            gm.startButton = CreateButton(heroCard.transform, "BtnStart", "OYNA", new Vector2(0, -60), new Vector2(340, 64), new Color(0.12f, 0.72f, 0.34f), out _);
            gm.shopButton = CreateButton(heroCard.transform, "BtnShop", "AVCI DÜKKANI", new Vector2(-95, -142), new Vector2(210, 52), new Color(0.20f, 0.45f, 0.85f), out _);
            gm.quitButton = CreateButton(heroCard.transform, "BtnQuit", "ÇIKIŞ", new Vector2(115, -142), new Vector2(160, 52), new Color(0.50f, 0.20f, 0.24f), out _);

            CreateText(menu.transform, "ControlsHint", "WASD: Hareket  •  Fare: Nişan  •  Sol Tık: Testere  •  SPACE: Zıpla  •  SHIFT: Atıl  •  ESC: Menü", 16, new Vector2(0, -250), new Vector2(960, 36), new Color(0.75f, 0.78f, 0.85f), TextAnchor.MiddleCenter);

            // 2. HUD PANEL
            GameObject hud = CreatePanel(canvasGo.transform, "HudPanel", Color.clear);
            gm.hudPanel = hud;

            // Berserk Screen Tint Overlay
            GameObject berserk = CreatePanel(hud.transform, "BerserkOverlay", new Color(0.95f, 0.15f, 0.05f, 0.16f));
            gm.berserkOverlay = berserk;
            berserk.SetActive(false);

            // Top-Left Card (HP + Dash)
            var leftCard = CreateBox(hud.transform, "LeftCard", new Vector2(18, -18), new Vector2(290, 88), new Vector2(0, 1), new Vector2(0, 1), new Color(0.06f, 0.08f, 0.13f, 0.82f));
            var hpBg = CreateBox(leftCard.transform, "HpBg", new Vector2(14, -12), new Vector2(262, 28), new Vector2(0, 1), new Vector2(0, 1), new Color(0.18f, 0.18f, 0.22f));
            var hpFillGo = CreateBox(hpBg.transform, "HpFill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one, new Color(0.90f, 0.20f, 0.24f));
            Image hpFillImg = hpFillGo.GetComponent<Image>();
            hpFillImg.type = Image.Type.Filled;
            hpFillImg.fillMethod = Image.FillMethod.Horizontal;
            gm.hpFill = hpFillImg;
            gm.hpText = CreateText(hpBg.transform, "HpText", "CAN 100/100", 16, Vector2.zero, new Vector2(262, 28), Color.white, TextAnchor.MiddleCenter);

            var dashBg = CreateBox(leftCard.transform, "DashBg", new Vector2(14, -48), new Vector2(262, 24), new Vector2(0, 1), new Vector2(0, 1), new Color(0.14f, 0.18f, 0.24f));
            var dashFillGo = CreateBox(dashBg.transform, "DashFill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one, new Color(0.15f, 0.78f, 0.95f));
            Image dashFillImg = dashFillGo.GetComponent<Image>();
            dashFillImg.type = Image.Type.Filled;
            dashFillImg.fillMethod = Image.FillMethod.Horizontal;
            gm.dashFill = dashFillImg;
            gm.dashText = CreateText(dashBg.transform, "DashText", "ATILMA [SHIFT]: HAZIR", 13, Vector2.zero, new Vector2(262, 24), Color.white, TextAnchor.MiddleCenter);

            // Top-Center Wave Pill
            var wavePill = CreateBox(hud.transform, "WavePill", new Vector2(0, -18), new Vector2(190, 42), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Color(0.08f, 0.10f, 0.16f, 0.88f));
            wavePill.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1);
            gm.waveText = CreateText(wavePill.transform, "WaveText", "DALGA 1", 22, Vector2.zero, new Vector2(190, 42), new Color(1f, 0.82f, 0.2f), TextAnchor.MiddleCenter);

            // Top-Right Card (Score, Gold, Combo)
            var rightCard = CreateBox(hud.transform, "RightCard", new Vector2(-18, -18), new Vector2(250, 74), new Vector2(1, 1), new Vector2(1, 1), new Color(0.06f, 0.08f, 0.13f, 0.82f));
            gm.scoreText = CreateTextAnchored(rightCard.transform, "ScoreText", "SKOR: 0", 20, new Vector2(-14, -10), new Vector2(220, 28), new Vector2(1, 1), Color.white, TextAnchor.MiddleRight);
            gm.goldText = CreateTextAnchored(rightCard.transform, "GoldText", "ALTIN: 0", 19, new Vector2(-14, -40), new Vector2(220, 26), new Vector2(1, 1), new Color(1f, 0.85f, 0.2f), TextAnchor.MiddleRight);
            gm.comboText = CreateTextAnchored(hud.transform, "ComboText", "", 28, new Vector2(-20, -102), new Vector2(340, 40), new Vector2(1, 1), new Color(1f, 0.50f, 0.12f), TextAnchor.MiddleRight);
            gm.comboText.gameObject.SetActive(false);

            // Crosshair & Banner
            CreateText(hud.transform, "Crosshair", "+", 28, Vector2.zero, new Vector2(40, 40), new Color(0.2f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter);
            gm.bannerText = CreateTextAnchored(hud.transform, "BannerText", "", 32, new Vector2(0, -82), new Vector2(760, 56), new Vector2(0.5f, 1), new Color(1f, 0.35f, 0.15f), TextAnchor.MiddleCenter);
            gm.bannerText.gameObject.SetActive(false);

            // Bottom Skill Bar (Q, E, C)
            CreateSkillSlot(hud.transform, "SkillQ", new Vector2(-120, 22), new Color(0.92f, 0.42f, 0.12f), out gm.skillQFill, out gm.skillQText);
            CreateSkillSlot(hud.transform, "SkillE", new Vector2(0, 22), new Color(0.92f, 0.16f, 0.34f), out gm.skillEFill, out gm.skillEText);
            CreateSkillSlot(hud.transform, "SkillC", new Vector2(120, 22), new Color(0.18f, 0.68f, 0.95f), out gm.skillCFill, out gm.skillCText);

            // Boss Bar above Skill Bar
            var bossRoot = CreateBox(hud.transform, "BossBarRoot", new Vector2(0, 114), new Vector2(480, 32), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Color(0.15f, 0.05f, 0.2f, 0.92f));
            bossRoot.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0);
            var bossFillGo = CreateBox(bossRoot.transform, "BossFill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one, new Color(0.78f, 0.14f, 0.88f));
            Image bossFillImg = bossFillGo.GetComponent<Image>();
            bossFillImg.type = Image.Type.Filled;
            bossFillImg.fillMethod = Image.FillMethod.Horizontal;
            gm.bossBarRoot = bossRoot;
            gm.bossHpFill = bossFillImg;
            gm.bossHpText = CreateText(bossRoot.transform, "BossHpText", "BAŞ HIRT", 17, Vector2.zero, new Vector2(480, 32), Color.white, TextAnchor.MiddleCenter);
            bossRoot.SetActive(false);

            // 3. SHOP PANEL
            GameObject shop = CreatePanel(canvasGo.transform, "ShopPanel", new Color(0.05f, 0.07f, 0.12f, 0.96f));
            gm.shopPanel = shop;
            var shopCard = CreateBox(shop.transform, "ShopCard", Vector2.zero, new Vector2(560, 560), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(0.09f, 0.11f, 0.18f, 0.98f));
            shopCard.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            CreateText(shopCard.transform, "ShopTitle", "AVCI DÜKKANI", 38, new Vector2(0, 230), new Vector2(500, 54), new Color(1f, 0.82f, 0.15f), TextAnchor.MiddleCenter);
            gm.shopGoldText = CreateText(shopCard.transform, "ShopGold", "MEVCUT ALTIN: 0", 22, new Vector2(0, 180), new Vector2(400, 36), new Color(1f, 0.88f, 0.2f), TextAnchor.MiddleCenter);

            gm.dmgButton = CreateButton(shopCard.transform, "BtnDmg", "HASAR", new Vector2(0, 115), new Vector2(470, 50), new Color(0.22f, 0.34f, 0.56f), out gm.dmgUpgradeText);
            gm.spdButton = CreateButton(shopCard.transform, "BtnSpd", "HIZ", new Vector2(0, 55), new Vector2(470, 50), new Color(0.22f, 0.34f, 0.56f), out gm.spdUpgradeText);
            gm.rateButton = CreateButton(shopCard.transform, "BtnRate", "DEVRİ", new Vector2(0, -5), new Vector2(470, 50), new Color(0.22f, 0.34f, 0.56f), out gm.rateUpgradeText);
            gm.hpButton = CreateButton(shopCard.transform, "BtnHp", "CAN", new Vector2(0, -65), new Vector2(470, 50), new Color(0.22f, 0.34f, 0.56f), out gm.hpUpgradeText);
            gm.magButton = CreateButton(shopCard.transform, "BtnMag", "MIKNATIS", new Vector2(0, -125), new Vector2(470, 50), new Color(0.22f, 0.34f, 0.56f), out gm.magUpgradeText);
            gm.shopBackButton = CreateButton(shopCard.transform, "BtnBack", "ANA MENÜYE DÖN", new Vector2(0, -210), new Vector2(280, 54), new Color(0.62f, 0.22f, 0.24f), out _);

            // 4. GAME OVER PANEL
            GameObject goPanel = CreatePanel(canvasGo.transform, "GameOverPanel", new Color(0.06f, 0.02f, 0.04f, 0.94f));
            gm.gameOverPanel = goPanel;
            var goCard = CreateBox(goPanel.transform, "GoCard", Vector2.zero, new Vector2(540, 470), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(0.11f, 0.07f, 0.10f, 0.98f));
            goCard.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            CreateText(goCard.transform, "GoTitle", "AV BİTTİ!", 48, new Vector2(0, 175), new Vector2(460, 64), new Color(1f, 0.28f, 0.28f), TextAnchor.MiddleCenter);
            gm.gameOverStatsText = CreateText(goCard.transform, "GoStats", "", 22, new Vector2(0, 65), new Vector2(480, 130), Color.white, TextAnchor.MiddleCenter);
            gm.retryButton = CreateButton(goCard.transform, "BtnRetry", "TEKRAR OYNA", new Vector2(0, -45), new Vector2(280, 56), new Color(0.12f, 0.70f, 0.34f), out _);
            gm.gameOverShopButton = CreateButton(goCard.transform, "BtnGoShop", "AVCI DÜKKANI", new Vector2(0, -115), new Vector2(280, 50), new Color(0.20f, 0.45f, 0.85f), out _);
            gm.gameOverMenuButton = CreateButton(goCard.transform, "BtnGoMenu", "ANA MENÜ", new Vector2(0, -180), new Vector2(280, 48), new Color(0.35f, 0.35f, 0.42f), out _);
        }

        private static void CreateMenuSkillBadge(Transform parent, string title, string desc, Vector2 pos, Color accent)
        {
            var card = CreateBox(parent, title, pos, new Vector2(188, 86), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(0.14f, 0.16f, 0.24f));
            card.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            CreateText(card.transform, "Title", title, 15, new Vector2(0, 18), new Vector2(176, 26), accent, TextAnchor.MiddleCenter);
            CreateText(card.transform, "Desc", desc, 12, new Vector2(0, -14), new Vector2(176, 36), new Color(0.85f, 0.88f, 0.94f), TextAnchor.MiddleCenter);
        }

        private static void CreateSkillSlot(Transform parent, string name, Vector2 pos, Color fillColor, out Image fillImg, out Text label)
        {
            var slot = CreateBox(parent, name, pos, new Vector2(104, 78), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Color(0.08f, 0.10f, 0.16f, 0.90f));
            slot.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0);
            var fillGo = CreateBox(slot.transform, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one, new Color(fillColor.r, fillColor.g, fillColor.b, 0.72f));
            fillImg = fillGo.GetComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Vertical;
            label = CreateText(slot.transform, "Label", name, 15, Vector2.zero, new Vector2(98, 72), Color.white, TextAnchor.MiddleCenter);
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            if (color.a > 0f)
            {
                Image img = go.AddComponent<Image>();
                img.color = color;
            }
            return go;
        }

        private static GameObject CreateBox(Transform parent, string name, Vector2 pos, Vector2 size, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, Vector2 pos, Vector2 size, Color color, TextAnchor align)
        {
            return CreateTextAnchored(parent, name, content, fontSize, pos, size, new Vector2(0.5f, 0.5f), color, align);
        }

        private static Text CreateTextAnchored(Transform parent, string name, string content, int fontSize, Vector2 pos, Vector2 size, Vector2 anchor, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Text txt = go.AddComponent<Text>();
            txt.font = defaultFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = align;
            txt.fontStyle = FontStyle.Bold;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, out Text labelText)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();
            labelText = CreateText(go.transform, "Label", label, 20, Vector2.zero, size, Color.white, TextAnchor.MiddleCenter);
            return btn;
        }

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
        }
    }
}
