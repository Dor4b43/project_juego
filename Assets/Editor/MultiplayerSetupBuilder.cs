using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using FishNet.Managing;

public class MultiplayerSetupBuilder : EditorWindow
{
    private const string GAME_SCENE_PATH = "Assets/Scenes/New Scene.unity";
    private const string MENU_SCENE_PATH = "Assets/Scenes/MenuPrincipal.unity";
    private const string STELLAR_WITCH_PREFAB_PATH = "Assets/Resources/StellarWitch.prefab";

    [MenuItem("Desarrollo / 10. Configurar Multijugador Completo (FishNet)")]
    public static void SetupMultiplayer()
    {
        if (EditorUtility.DisplayDialog(
            "Configurar Multijugador FishNet",
            "Esto configurará automáticamente:\n\n" +
            "• FishNet NetworkManager en la escena\n" +
            "• 2 Spawn Points visibles en escena\n" +
            "• GameNetworkManager con referencias\n" +
            "• Menú Principal con botones Host/Unirse\n\n" +
            "¿Continuar?",
            "Configurar", "Cancelar"))
        {
            RunSetup();
        }
    }

    static void RunSetup()
    {
        SetupMenuScene();
        SetupGameScene();
        SetupBuildSettings();

        EditorUtility.DisplayDialog(
            "¡Multijugador Configurado!",
            "✅ Todo listo.\n\n" +
            "Para probar:\n" +
            "1. Abre la escena MenuPrincipal\n" +
            "2. Pulsa PLAY\n" +
            "3. Presiona HOST para iniciar como servidor\n\n",
            "¡Entendido!");

        Debug.Log("🎮 [Multijugador] Configuración completa. Todo listo para jugar en red.");
    }

    // ════════════════════════════════════════════════════════════════════════
    //  PASO 1: CREAR MENU PRINCIPAL
    // ════════════════════════════════════════════════════════════════════════

    static void SetupMenuScene()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

        Scene menuScene;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MENU_SCENE_PATH) != null)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            menuScene = EditorSceneManager.OpenScene(MENU_SCENE_PATH);
        }
        else
        {
            menuScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(menuScene, MENU_SCENE_PATH);
        }

        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("UI_Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasObj.AddComponent<GraphicRaycaster>();

            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        GameObject canvasGO = canvas.gameObject;

        NetworkMenuController nmc = canvasGO.GetComponent<NetworkMenuController>()
                                    ?? canvasGO.AddComponent<NetworkMenuController>();
        nmc.gameSceneName = "New Scene";

        GameObject mainPanel = BuildOrClearPanel(canvasGO.transform, "Panel_Red_Main",
            new Vector2(0.35f, 0.1f), new Vector2(0.65f, 0.45f), 
            new Color(0f, 0f, 0f, 0.75f));
        nmc.mainPanel = mainPanel;

        BuildLabel(mainPanel.transform, "Label_Titulo", "MODO MULTIJUGADOR", 0.90f, 22, Color.white, FontStyle.Bold);

        BuildButton(mainPanel.transform, "Btn_Host", "🖥  CREAR PARTIDA (Host)", 0.65f,
            new Color(0.15f, 0.50f, 0.20f), nmc, "OnHostPressed");
        BuildButton(mainPanel.transform, "Btn_Join", "🌐  UNIRSE", 0.35f,
            new Color(0.15f, 0.35f, 0.60f), nmc, "OnJoinPressed");
        BuildButton(mainPanel.transform, "Btn_Quit", "✖  SALIR", 0.05f,
            new Color(0.60f, 0.15f, 0.15f), nmc, "OnQuitPressed");

        GameObject clientPanel = BuildOrClearPanel(canvasGO.transform, "Panel_Red_IP",
            new Vector2(0.30f, 0.20f), new Vector2(0.70f, 0.50f),
            new Color(0f, 0f, 0f, 0.85f));
        clientPanel.SetActive(false);
        nmc.clientPanel = clientPanel;

        BuildLabel(clientPanel.transform, "Label_IP", "Dirección IP del servidor:", 0.85f, 22, Color.white, FontStyle.Normal);
        InputField ipField = BuildInputField(clientPanel.transform, "Input_IP", "127.0.0.1", 0.50f);
        nmc.ipInputField = ipField;

        BuildButton(clientPanel.transform, "Btn_Confirm", "✔ CONECTAR", 0.15f,
            new Color(0.15f, 0.50f, 0.20f), nmc, "OnConfirmJoinPressed", 0.05f, 0.48f);
        BuildButton(clientPanel.transform, "Btn_Back", "← VOLVER", 0.15f,
            new Color(0.3f, 0.3f, 0.3f), nmc, "OnBackPressed", 0.52f, 0.95f);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("✅ MenuPrincipal actualizado con layout limpio y botones arreglados.");
    }

    // ════════════════════════════════════════════════════════════════════════
    //  PASO 2: CONFIGURAR ESCENA DE JUEGO
    // ════════════════════════════════════════════════════════════════════════

    static void SetupGameScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GAME_SCENE_PATH) == null)
        {
            Debug.LogError("[Multijugador] La escena New Scene no existe.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene gameScene = EditorSceneManager.OpenScene(GAME_SCENE_PATH);

        // 1. Entorno Básico
        GameObject plane = GameObject.Find("Plane");
        if (plane == null)
        {
            plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "Plane";
            plane.transform.localScale = new Vector3(5, 1, 5);
        }

        Light[] lights = Object.FindObjectsOfType<Light>();
        if (lights.Length == 0)
        {
            GameObject lightGO = new GameObject("Directional Light");
            Light l = lightGO.AddComponent<Light>();
            l.type = LightType.Directional;
            lightGO.transform.rotation = Quaternion.Euler(50, -30, 0);
        }

        // 2. Cámara
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            cam = camGO.AddComponent<Camera>();
            camGO.transform.position = new Vector3(0, 10, -10);
            camGO.transform.rotation = Quaternion.Euler(45, 0, 0);
        }
        if (cam.gameObject.GetComponent<CameraFollow>() == null)
            cam.gameObject.AddComponent<CameraFollow>();

        // 3. UI de la Bruja (WitchHealthBar)
        GameObject uiCanvas = GameObject.Find("UI_Canvas");
        if (uiCanvas == null)
        {
            uiCanvas = new GameObject("UI_Canvas");
            Canvas c = uiCanvas.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            uiCanvas.AddComponent<CanvasScaler>();
            uiCanvas.AddComponent<GraphicRaycaster>();
        }
        
        if (GameObject.Find("WitchHealthBar") == null)
        {
            GameObject sliderGO = new GameObject("WitchHealthBar");
            sliderGO.transform.SetParent(uiCanvas.transform, false);
            Slider slider = sliderGO.AddComponent<Slider>();
            RectTransform rt = sliderGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.05f, 0.9f);
            rt.anchorMax = new Vector2(0.3f, 0.95f);
            
            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(sliderGO.transform, false);
            Image bgImg = bg.AddComponent<Image>();
            bgImg.color = Color.black;
            RectTransform bgRT = bg.GetComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one; bgRT.sizeDelta = Vector2.zero;

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderGO.transform, false);
            RectTransform faRT = fillArea.AddComponent<RectTransform>();
            faRT.anchorMin = Vector2.zero; faRT.anchorMax = Vector2.one; faRT.sizeDelta = Vector2.zero;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = Color.red;
            RectTransform fRT = fill.GetComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero; fRT.anchorMax = Vector2.one; fRT.sizeDelta = Vector2.zero;

            slider.fillRect = fRT;
        }

        // 4. Configurar NetworkManager y GameNetworkManager
        MyPlayerSpawner oldSpawner = Object.FindObjectOfType<MyPlayerSpawner>();
        if (oldSpawner != null) Object.DestroyImmediate(oldSpawner.gameObject);

        NetworkManager nm = Object.FindObjectOfType<NetworkManager>();
        if (nm == null)
        {
            GameObject nmGO = new GameObject("--- FishNet NetworkManager ---");
            nm = nmGO.AddComponent<NetworkManager>();
        }

        GameNetworkManager gnm = Object.FindObjectOfType<GameNetworkManager>();
        if (gnm == null)
        {
            GameObject gnmGO = new GameObject("--- GameNetworkManager ---");
            gnm = gnmGO.AddComponent<GameNetworkManager>();
        }

        // 5. Crear Prefabs y DefaultPrefabObjects
        GameObject stellarPrefab = BuildNetworkStellarWitch();
        GameObject robotPrefab = BuildNetworkRobotKyle();

        string defPath = "Assets/DefaultPrefabObjects.asset";
        FishNet.Managing.Object.DefaultPrefabObjects defObjs = AssetDatabase.LoadAssetAtPath<FishNet.Managing.Object.DefaultPrefabObjects>(defPath);
        if (defObjs == null)
        {
            defObjs = ScriptableObject.CreateInstance<FishNet.Managing.Object.DefaultPrefabObjects>();
            AssetDatabase.CreateAsset(defObjs, defPath);
        }

        // Limpiar la lista de prefabs para evitar duplicados
        defObjs.Clear();

        if (stellarPrefab != null) defObjs.AddObject(stellarPrefab.GetComponent<FishNet.Object.NetworkObject>());
        if (robotPrefab != null) defObjs.AddObject(robotPrefab.GetComponent<FishNet.Object.NetworkObject>());
        EditorUtility.SetDirty(defObjs);

        SerializedObject so = new SerializedObject(nm.SpawnablePrefabs);
        so.Update();
        SerializedProperty sp = so.FindProperty("_prefabs");
        if (sp != null)
        {
            sp.objectReferenceValue = defObjs;
            so.ApplyModifiedProperties();
        }

        gnm.networkPlayerPrefab = stellarPrefab;
        gnm.networkEnemyPrefab = robotPrefab;
        gnm.spawnPoint0 = CreateOrFindSpawn(null, "SpawnPoint_Red",   new Vector3(-5f, 1f, -5f), 0, "sv_label_3");
        gnm.spawnPoint1 = CreateOrFindSpawn(null, "SpawnPoint_Green", new Vector3(5f, 1f, 5f),   1, "sv_label_4");

        // Limpiar cualquier robot residual en la escena
        RobotAI[] oldRobots = Object.FindObjectsOfType<RobotAI>();
        foreach (var oldR in oldRobots)
        {
            Object.DestroyImmediate(oldR.gameObject);
        }

        EditorUtility.SetDirty(gnm);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("✅ New Scene configurada para multijugador con Robot y Bruja.");
    }

    static GameObject BuildNetworkStellarWitch()
    {
        string path = "Assets/NetworkStellarWitch.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) AssetDatabase.DeleteAsset(path);

        GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/StellarWitch3D/Prefabs/StellarWitch.prefab");
        if (basePrefab == null) basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/StellarWitch.prefab");
        if (basePrefab == null) return null;

        GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        root.name = "NetworkStellarWitch";
        PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        
        foreach(Transform t in root.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);

        if (root.GetComponent<CharacterController>() == null) root.AddComponent<CharacterController>();
        if (root.GetComponent<FishNet.Object.NetworkObject>() == null) root.AddComponent<FishNet.Object.NetworkObject>();
        if (root.GetComponent<FishNet.Component.Transforming.NetworkTransform>() == null) root.AddComponent<FishNet.Component.Transforming.NetworkTransform>();
        if (root.GetComponent<FishNet.Component.Animating.NetworkAnimator>() == null) root.AddComponent<FishNet.Component.Animating.NetworkAnimator>();
        if (root.GetComponent<PlayerController>() == null) root.AddComponent<PlayerController>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return saved;
    }

    static GameObject BuildNetworkRobotKyle()
    {
        string path = "Assets/NetworkRobotKyle.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) AssetDatabase.DeleteAsset(path);

        GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityTechnologies/SpaceRobotKyle/Prefabs/RobotKyle.prefab");
        if (basePrefab == null) return null;

        GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        root.name = "NetworkRobotKyle";
        PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        
        foreach(Transform t in root.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);

        if (root.GetComponent<FishNet.Object.NetworkObject>() == null) root.AddComponent<FishNet.Object.NetworkObject>();
        if (root.GetComponent<FishNet.Component.Transforming.NetworkTransform>() == null) root.AddComponent<FishNet.Component.Transforming.NetworkTransform>();
        if (root.GetComponent<FishNet.Component.Animating.NetworkAnimator>() == null) root.AddComponent<FishNet.Component.Animating.NetworkAnimator>();
        if (root.GetComponent<CapsuleCollider>() == null) 
        {
            var coll = root.AddComponent<CapsuleCollider>();
            coll.height = 2f; coll.center = new Vector3(0, 1f, 0);
        }
        
        RobotAI ai = root.GetComponent<RobotAI>();
        if (ai == null) ai = root.AddComponent<RobotAI>();

        // Crear Canvas flotante para el robot
        GameObject canvasGO = new GameObject("HealthCanvas");
        canvasGO.transform.SetParent(root.transform, false);
        canvasGO.transform.localPosition = new Vector3(0, 2.2f, 0);
        canvasGO.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        
        GameObject sliderGO = new GameObject("Slider");
        sliderGO.transform.SetParent(canvasGO.transform, false);
        Slider slider = sliderGO.AddComponent<Slider>();
        slider.GetComponent<RectTransform>().sizeDelta = new Vector2(100, 15);
        
        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(sliderGO.transform, false);
        bg.AddComponent<Image>().color = Color.black;
        RectTransform bgRT = bg.GetComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one; bgRT.sizeDelta = Vector2.zero;

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderGO.transform, false);
        RectTransform faRT = fillArea.AddComponent<RectTransform>();
        faRT.anchorMin = new Vector2(0, 0); faRT.anchorMax = new Vector2(1, 1); faRT.sizeDelta = Vector2.zero;

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        fill.AddComponent<Image>().color = Color.red;
        RectTransform fRT = fill.GetComponent<RectTransform>();
        fRT.anchorMin = Vector2.zero; fRT.anchorMax = Vector2.one; fRT.sizeDelta = Vector2.zero;
        
        slider.fillRect = fRT;
        ai.healthBar = slider;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return saved;
    }

    static Transform CreateOrFindSpawn(Transform parent, string goName, Vector3 pos, int idx, string iconName)
    {
        GameObject sp = GameObject.Find(goName);
        if (sp == null)
        {
            sp = new GameObject(goName);
            sp.transform.SetParent(parent, false);
        }

        sp.transform.position = pos;
        var icon = EditorGUIUtility.IconContent(iconName);
        if (icon?.image != null) EditorGUIUtility.SetIconForObject(sp, (Texture2D)icon.image);

        return sp.transform;
    }

    static void SetupBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MENU_SCENE_PATH) != null)
            scenes.Add(new EditorBuildSettingsScene(MENU_SCENE_PATH, true));

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GAME_SCENE_PATH) != null)
            scenes.Add(new EditorBuildSettingsScene(GAME_SCENE_PATH, true));

        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("✅ Build Settings configurados. Index 0 = Menú, Index 1 = Juego.");
    }

    // ════════════════════════════════════════════════════════════════════════
    //  UI Helpers
    // ════════════════════════════════════════════════════════════════════════

    static GameObject BuildOrClearPanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Color col)
    {
        Transform existing = parent.Find(name);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<Image>().color = col;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.sizeDelta = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;

        return go;
    }

    static void BuildLabel(Transform parent, string name, string text, float anchorY, int size, Color col, FontStyle style)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text t = go.AddComponent<Text>();
        t.text = text;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.fontStyle = style;
        t.color = col;
        t.alignment = TextAnchor.MiddleCenter;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, anchorY - 0.1f);
        rt.anchorMax = new Vector2(1f, anchorY + 0.1f);
        rt.sizeDelta = Vector2.zero;
    }

    static void BuildButton(Transform parent, string name, string label, float anchorY,
        Color bgColor, NetworkMenuController target, string methodName,
        float anchorMinX = 0.08f, float anchorMaxX = 0.92f)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<Image>().color = bgColor;
        Button btn = go.AddComponent<Button>();

        ColorBlock cb = btn.colors;
        cb.highlightedColor = bgColor * 1.25f;
        cb.pressedColor     = bgColor * 0.75f;
        btn.colors = cb;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(anchorMinX, anchorY - 0.075f);
        rt.anchorMax = new Vector2(anchorMaxX, anchorY + 0.075f);
        rt.sizeDelta = Vector2.zero;

        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(go.transform, false);
        Text t = textGO.AddComponent<Text>();
        t.text = label;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 20;
        t.fontStyle = FontStyle.Bold;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;

        RectTransform textRT = textGO.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.sizeDelta = Vector2.zero;

        UnityEditor.Events.UnityEventTools.AddStringPersistentListener(
            btn.onClick,
            new UnityEngine.Events.UnityAction<string>(target.SendMessage),
            methodName
        );
    }

    static InputField BuildInputField(Transform parent, string name, string defaultText, float anchorY)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image bg = go.AddComponent<Image>();
        bg.color = new Color(0.9f, 0.9f, 0.9f, 1f);

        InputField inputField = go.AddComponent<InputField>();

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.1f, anchorY - 0.08f);
        rt.anchorMax = new Vector2(0.9f, anchorY + 0.08f);
        rt.sizeDelta = Vector2.zero;

        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(go.transform, false);
        Text t = textGO.AddComponent<Text>();
        t.text = defaultText;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 20;
        t.color = Color.black;
        t.alignment = TextAnchor.MiddleCenter;

        RectTransform textRT = textGO.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.sizeDelta = Vector2.zero;

        inputField.textComponent = t;
        inputField.text = defaultText;

        return inputField;
    }
}
