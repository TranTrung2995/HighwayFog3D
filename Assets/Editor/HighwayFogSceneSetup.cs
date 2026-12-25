#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HighwayFog3D.Editor
{
    public static class HighwayFogSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/HighwaySurvival.unity";

        [MenuItem("HighwayFog3D/Tạo Scene Chơi Ngay")]
        public static void CreatePlayableScene()
        {
            EnsureTag("Obstacle");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupLightingAndFog();

            GameObject managerObj = new GameObject("GameManager");
            GameManager gm = managerObj.AddComponent<GameManager>();
            SurvivalStats stats = managerObj.AddComponent<SurvivalStats>();

            GameObject highwayObj = new GameObject("HighwayGenerator");
            HighwayGenerator highway = highwayObj.AddComponent<HighwayGenerator>();

            GameObject carObj = CreateCar();
            CarController car = carObj.GetComponent<CarController>();

            GameObject playerObj = CreatePlayer();
            PlayerController player = playerObj.GetComponent<PlayerController>();

            GameObject fogObj = CreateFogWall();
            FogWall fogWall = fogObj.GetComponent<FogWall>();

            CameraFollow camFollow = CreateCamera();

            HighwayHUD hud = CreateHUD(gm);

            gm.stats = stats;
            gm.car = car;
            gm.player = player;
            gm.fogWall = fogWall;
            gm.highway = highway;
            gm.cameraFollow = camFollow;
            gm.hud = hud;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);

            Debug.Log("HighwayFog3D: Đã tạo xong scene! Nhấn nút Play để chơi thử ngay.");
        }

        private static void SetupLightingAndFog()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.56f, 0.62f, 0.66f);
            RenderSettings.fogDensity = 0.008f;
            RenderSettings.ambientLight = new Color(0.45f, 0.48f, 0.52f);

            GameObject sunObj = new GameObject("Directional Light");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.91f, 0.78f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sunObj.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
        }

        private static CameraFollow CreateCamera()
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.56f, 0.62f, 0.66f);
            cam.farClipPlane = 300f;
            camObj.AddComponent<AudioListener>();
            camObj.transform.position = new Vector3(0f, 5.2f, -10.5f);
            return camObj.AddComponent<CameraFollow>();
        }

        private static Material MakeMat(Color color, bool transparent = false)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material mat = new Material(shader) { color = color };
            if (transparent)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
            }
            return mat;
        }

        private static GameObject CreateCar()
        {
            GameObject carObj = new GameObject("PlayerCar");
            carObj.transform.position = Vector3.zero;

            BoxCollider col = carObj.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.8f, 0f);
            col.size = new Vector3(2.0f, 1.4f, 4.2f);

            Rigidbody rb = carObj.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            GameObject bodyRoot = new GameObject("BodyRoot");
            bodyRoot.transform.SetParent(carObj.transform, false);

            Material paintMat = MakeMat(new Color(0.18f, 0.48f, 0.78f));
            Material glassMat = MakeMat(new Color(0.15f, 0.22f, 0.28f));
            Material wheelMat = MakeMat(new Color(0.10f, 0.10f, 0.11f));
            Material lightMat = MakeMat(new Color(1.0f, 0.96f, 0.72f));

            AddPart(bodyRoot.transform, PrimitiveType.Cube, "Chassis", new Vector3(0f, 0.65f, 0f), new Vector3(2.0f, 0.7f, 4.2f), paintMat);
            AddPart(bodyRoot.transform, PrimitiveType.Cube, "Cabin", new Vector3(0f, 1.25f, -0.2f), new Vector3(1.75f, 0.65f, 2.2f), paintMat);
            AddPart(bodyRoot.transform, PrimitiveType.Cube, "Windshield", new Vector3(0f, 1.25f, 0.92f), new Vector3(1.62f, 0.45f, 0.12f), glassMat);
            AddPart(bodyRoot.transform, PrimitiveType.Cube, "HeadlightL", new Vector3(-0.68f, 0.68f, 2.12f), new Vector3(0.42f, 0.22f, 0.08f), lightMat);
            AddPart(bodyRoot.transform, PrimitiveType.Cube, "HeadlightR", new Vector3(0.68f, 0.68f, 2.12f), new Vector3(0.42f, 0.22f, 0.08f), lightMat);

            Vector3[] wheelPositions =
            {
                new Vector3(-1.02f, 0.38f, 1.25f),
                new Vector3(1.02f, 0.38f, 1.25f),
                new Vector3(-1.02f, 0.38f, -1.25f),
                new Vector3(1.02f, 0.38f, -1.25f)
            };
            Transform[] wheelTransforms = new Transform[wheelPositions.Length];
            for (int i = 0; i < wheelPositions.Length; i++)
            {
                GameObject w = AddPart(carObj.transform, PrimitiveType.Cylinder, $"Wheel_{i}", wheelPositions[i], new Vector3(0.72f, 0.24f, 0.72f), wheelMat);
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheelTransforms[i] = w.transform;
            }

            CarController cc = carObj.AddComponent<CarController>();
            cc.bodyTransform = bodyRoot.transform;
            cc.wheels = wheelTransforms;
            return carObj;
        }

        private static GameObject CreatePlayer()
        {
            GameObject playerObj = new GameObject("PlayerCharacter");
            playerObj.transform.position = new Vector3(-2.3f, 0f, 0f);

            Material shirtMat = MakeMat(new Color(0.88f, 0.56f, 0.16f));
            Material skinMat = MakeMat(new Color(0.92f, 0.76f, 0.62f));
            Material bagMat = MakeMat(new Color(0.28f, 0.34f, 0.22f));

            AddPart(playerObj.transform, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.9f, 0f), new Vector3(0.65f, 0.9f, 0.65f), shirtMat);
            AddPart(playerObj.transform, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.65f, 0f), new Vector3(0.45f, 0.45f, 0.45f), skinMat);
            AddPart(playerObj.transform, PrimitiveType.Cube, "Backpack", new Vector3(0f, 1.0f, -0.36f), new Vector3(0.48f, 0.6f, 0.24f), bagMat);

            playerObj.AddComponent<PlayerController>();
            playerObj.SetActive(false);
            return playerObj;
        }

        private static GameObject CreateFogWall()
        {
            GameObject fogObj = new GameObject("FogWall");
            fogObj.transform.position = new Vector3(0f, 0f, -65f);

            Material denseMat = MakeMat(new Color(0.42f, 0.50f, 0.56f, 0.92f), true);
            Material veilMat = MakeMat(new Color(0.55f, 0.64f, 0.70f, 0.45f), true);

            AddPart(fogObj.transform, PrimitiveType.Cube, "CoreWall", new Vector3(0f, 12f, -2f), new Vector3(360f, 34f, 4f), denseMat);
            AddPart(fogObj.transform, PrimitiveType.Cube, "FrontVeil1", new Vector3(0f, 10f, 2f), new Vector3(360f, 28f, 1f), veilMat);
            AddPart(fogObj.transform, PrimitiveType.Cube, "FrontVeil2", new Vector3(0f, 9f, 5.5f), new Vector3(360f, 24f, 1f), veilMat);

            fogObj.AddComponent<FogWall>();
            return fogObj;
        }

        private static GameObject AddPart(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            return go;
        }

        private static HighwayHUD CreateHUD(GameManager gm)
        {
            // EventSystem using new Input System UI module
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            GameObject canvasObj = new GameObject("HUDCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            canvasObj.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            HighwayHUD hud = canvasObj.AddComponent<HighwayHUD>();

            // Left panel: Survival bars
            GameObject leftPanel = MakePanel(canvasObj.transform, "StatsPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(260f, 182f), new Color(0f, 0f, 0f, 0.45f));
            hud.healthFill = MakeBar(leftPanel.transform, "HP", 0, new Color(0.88f, 0.24f, 0.24f), font);
            hud.hungerFill = MakeBar(leftPanel.transform, "Đói", 1, new Color(0.95f, 0.62f, 0.16f), font);
            hud.thirstFill = MakeBar(leftPanel.transform, "Nước", 2, new Color(0.22f, 0.72f, 1.00f), font);
            hud.fuelFill = MakeBar(leftPanel.transform, "Xăng", 3, new Color(0.95f, 0.85f, 0.20f), font);
            hud.durabilityFill = MakeBar(leftPanel.transform, "Xe", 4, new Color(0.45f, 0.82f, 0.56f), font);

            // Top-right: Distance, Fog distance, Chests
            GameObject rightPanel = MakePanel(canvasObj.transform, "InfoPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(270f, 108f), new Color(0f, 0f, 0f, 0.45f));
            hud.distanceText = MakeText(rightPanel.transform, "Quãng đường: 0 m", font, 18, TextAnchor.MiddleRight, new Vector2(-12f, -18f), new Vector2(246f, 28f), Color.white);
            hud.chestsText = MakeText(rightPanel.transform, "Rương đã mở: 0", font, 16, TextAnchor.MiddleRight, new Vector2(-12f, -48f), new Vector2(246f, 24f), new Color(1f, 0.88f, 0.4f));
            hud.fogDistanceText = MakeText(rightPanel.transform, "Sương mù cách: 42 m", font, 18, TextAnchor.MiddleRight, new Vector2(-12f, -80f), new Vector2(246f, 28f), new Color(0.85f, 0.92f, 1f));

            // Bottom-left: Speed
            hud.speedText = MakeAnchoredText(canvasObj.transform, "0 km/h", font, 30, TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(24f, 48f), new Vector2(220f, 44f), Color.white);

            // Bottom-center: Controls hint
            hud.modeText = MakeAnchoredText(canvasObj.transform, "WASD: Lái xe | Shift: Tăng tốc | [E]: Xuống xe", font, 15, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(760f, 28f), new Color(0.9f, 0.9f, 0.9f, 0.9f));

            // Center prompt
            hud.promptText = MakeAnchoredText(canvasObj.transform, "[E] Mở rương", font, 24, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.36f), Vector2.zero, new Vector2(460f, 40f), new Color(1f, 0.92f, 0.36f));
            hud.promptText.gameObject.SetActive(false);

            // Top-center toast
            hud.toastText = MakeAnchoredText(canvasObj.transform, "", font, 20, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.86f), Vector2.zero, new Vector2(720f, 38f), Color.white);
            hud.toastText.gameObject.SetActive(false);

            // Game Over Panel
            GameObject goPanel = MakePanel(canvasObj.transform, "GameOverPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 250f), new Color(0.08f, 0.08f, 0.1f, 0.92f));
            MakeAnchoredText(goPanel.transform, "GAME OVER", font, 38, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(360f, 52f), new Color(1f, 0.35f, 0.3f));
            hud.gameOverSummaryText = MakeAnchoredText(goPanel.transform, "Quãng đường: 0 m\nRương đã mở: 0", font, 20, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.50f), Vector2.zero, new Vector2(360f, 70f), Color.white);

            // Restart Button
            GameObject btnObj = new GameObject("RestartButton");
            btnObj.transform.SetParent(goPanel.transform, false);
            RectTransform btnRect = btnObj.AddComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0.5f, 0.18f);
            btnRect.anchorMax = new Vector2(0.5f, 0.18f);
            btnRect.sizeDelta = new Vector2(180f, 44f);
            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.color = new Color(0.22f, 0.62f, 0.35f);
            Button btn = btnObj.AddComponent<Button>();
            UnityEventTools.AddPersistentListener(btn.onClick, gm.RestartGame);
            MakeAnchoredText(btnObj.transform, "Chơi lại", font, 20, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 44f), Color.white);

            goPanel.SetActive(false);
            hud.gameOverPanel = goPanel;

            return hud;
        }

        private static GameObject MakePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color bgColor)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            RectTransform rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Image img = panel.AddComponent<Image>();
            img.color = bgColor;
            return panel;
        }

        private static Image MakeBar(Transform parent, string label, int index, Color fillColor, Font font)
        {
            float y = -22f - index * 34f;
            MakeAnchoredText(parent, label, font, 15, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(12f, y), new Vector2(56f, 22f), Color.white);

            GameObject bg = new GameObject($"Bar_{label}_BG");
            bg.transform.SetParent(parent, false);
            RectTransform bgRt = bg.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 1f);
            bgRt.anchorMax = new Vector2(0f, 1f);
            bgRt.pivot = new Vector2(0f, 0.5f);
            bgRt.anchoredPosition = new Vector2(68f, y);
            bgRt.sizeDelta = new Vector2(176f, 18f);
            bg.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 0.85f);

            GameObject fill = new GameObject($"Bar_{label}_Fill");
            fill.transform.SetParent(bg.transform, false);
            RectTransform fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            Image fImg = fill.AddComponent<Image>();
            fImg.sprite = GetSolidSprite();
            fImg.color = fillColor;
            fImg.type = Image.Type.Filled;
            fImg.fillMethod = Image.FillMethod.Horizontal;
            fImg.fillAmount = 1f;
            return fImg;
        }

        private static Sprite GetSolidSprite()
        {
            const string spritePath = "Assets/UI_SolidWhite.png";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (existing != null) return existing;

            Texture2D tex = new Texture2D(2, 2);
            Color[] pixels = { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(spritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(spritePath);
            TextureImporter importer = AssetImporter.GetAtPath(spritePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        }

        private static Text MakeText(Transform parent, string content, Font font, int fontSize, TextAnchor align, Vector2 topRightOffset, Vector2 size, Color color)
        {
            GameObject go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = topRightOffset;
            rt.sizeDelta = size;
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            return txt;
        }

        private static Text MakeAnchoredText(Transform parent, string content, Font font, int fontSize, TextAnchor align, Vector2 anchor, Vector2 anchoredPos, Vector2 size, Color color)
        {
            GameObject go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            return txt;
        }

        private static void EnsureTag(string tagName)
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName) return;
            }
            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
            tagManager.ApplyModifiedProperties();
        }

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
            {
                if (s.path == path) return;
            }
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
