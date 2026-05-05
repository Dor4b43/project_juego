using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

public class SetupGameScene : EditorWindow
{
    [MenuItem("Tools/Generar Escena Multiplayer")]
    public static void CreateScene()
    {
        // --- LIMPIEZA DE ESCENA ---
        string[] objetosABorrar = { "PlanoGeneral", "StellarWitch", "RobotKyleEnemigo", "RobotEnemigo", "Canvas", "EventSystem", "Directional Light", "NetworkManager" };
        foreach (GameObject obj in Object.FindObjectsOfType<GameObject>())
        {
            foreach (string nombre in objetosABorrar)
            {
                if (obj.name.Contains(nombre))
                {
                    DestroyImmediate(obj);
                    break;
                }
            }
        }

        // 1. Crear el plano general
        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "PlanoGeneral";
        plane.transform.localScale = new Vector3(20, 1, 20); 
        plane.GetComponent<Renderer>().sharedMaterial.color = new Color(0.2f, 0.4f, 0.2f); 

        // 2. Modificar Prefab de la Bruja para FishNet (Añadir NetworkObject y PlayerController)
        string witchPath = "Assets/StellarWitch3D/Prefabs/StellarWitch.prefab";
        GameObject witchContents = PrefabUtility.LoadPrefabContents(witchPath);
        if (witchContents.GetComponent<FishNet.Object.NetworkObject>() == null)
            witchContents.AddComponent<FishNet.Object.NetworkObject>();
        if (witchContents.GetComponent<PlayerController>() == null)
            witchContents.AddComponent<PlayerController>();
        PrefabUtility.SaveAsPrefabAsset(witchContents, witchPath);
        PrefabUtility.UnloadPrefabContents(witchContents);

        // 3. Crear el NetworkManager de FishNet
        AssetDatabase.Refresh(); // Forzar a Unity a reconocer los componentes recién guardados
        
        GameObject networkManagerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FishNet/Demos/Prefabs/NetworkManager.prefab");
        if (networkManagerPrefab != null)
        {
            GameObject nmObj = (GameObject)PrefabUtility.InstantiatePrefab(networkManagerPrefab);
            nmObj.name = "NetworkManager";
            
            // ¡CLAVE! Desempaquetar el prefab para que Unity no borre los cambios al darle Play
            PrefabUtility.UnpackPrefabInstance(nmObj, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            
            // Destruir el PlayerSpawner defectuoso de FishNet
            FishNet.Component.Spawning.PlayerSpawner spawner = nmObj.GetComponentInChildren<FishNet.Component.Spawning.PlayerSpawner>();
            if (spawner != null) DestroyImmediate(spawner);
            
            // Añadir nuestro Spawner Inquebrantable
            MyPlayerSpawner mySpawner = nmObj.AddComponent<MyPlayerSpawner>();
            
            // Refrescar para asegurar que Resources lo ve
            AssetDatabase.Refresh();
        }
        else
        {
            Debug.LogError("No se encontró NetworkManager.prefab en FishNet/Demos/Prefabs/!");
        }

        // 4. Crear al Robot (SpaceRobotKyle)
        GameObject robotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityTechnologies/SpaceRobotKyle/Prefabs/RobotKyle.prefab");
        GameObject robot;
        if (robotPrefab != null)
        {
            robot = (GameObject)PrefabUtility.InstantiatePrefab(robotPrefab);
            robot.name = "RobotKyleEnemigo";
        }
        else
        {
            robot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            robot.name = "RobotEnemigo";
        }
        robot.transform.position = new Vector3(8, 0, 8);
        RobotAI robotAI = robot.AddComponent<RobotAI>();
        // Añadir NetworkObject al robot para que sincronice su vida e IA
        if (robot.GetComponent<FishNet.Object.NetworkObject>() == null)
            robot.AddComponent<FishNet.Object.NetworkObject>();

        // 5. Configurar Cámara Principal
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            mainCam = camObj.AddComponent<Camera>();
            camObj.tag = "MainCamera";
        }
        CameraFollow camFollow = mainCam.gameObject.GetComponent<CameraFollow>();
        if (camFollow == null) camFollow = mainCam.gameObject.AddComponent<CameraFollow>();

        // 6. Configurar Canvas para la UI
        GameObject canvasObj = new GameObject("Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        // Barra de Salud de la Bruja (Se vincula dinámicamente cuando el jugador hace Spawn)
        Slider witchHealth = CreateHealthBar(canvasObj.transform, "WitchHealthBar", new Vector2(-250, 50), Color.green, "Salud Bruja");

        // Barra de Salud del Robot (FLOTANTE ENCIMA DE SU CABEZA)
        Slider robotHealth = CreateFloatingHealthBar(robot.transform, "RobotHealthBar");
        robotAI.healthBar = robotHealth;

        // Crear el EventSystem para que la UI funcione
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // Luz direccional
        if (Object.FindObjectOfType<Light>() == null)
        {
            GameObject lightObj = new GameObject("Directional Light");
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            lightObj.transform.rotation = Quaternion.Euler(50, -30, 0);
        }

        Debug.Log("¡Escena Multiplayer generada exitosamente! Puedes darle a Play.");
    }

    private static Slider CreateFloatingHealthBar(Transform parent, string name)
    {
        // Canvas World Space
        GameObject canvasObj = new GameObject(name + "_Canvas");
        canvasObj.transform.SetParent(parent, false);
        canvasObj.transform.localPosition = new Vector3(0, 2.5f, 0); // Flotando encima de la cabeza
        
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        
        RectTransform canvasRT = canvasObj.GetComponent<RectTransform>();
        // Tamaño ajustado para espacio 3D (valores grandes, escala pequeña para no verse borroso)
        canvasRT.sizeDelta = new Vector2(100f, 15f);
        canvasRT.localScale = new Vector3(0.02f, 0.02f, 0.02f);

        // Fondo
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = Color.black;
        RectTransform bgRT = bgObj.GetComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.sizeDelta = Vector2.zero;

        // Área de llenado
        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(canvasObj.transform, false);
        RectTransform fillAreaRT = fillArea.AddComponent<RectTransform>();
        fillAreaRT.anchorMin = Vector2.zero;
        fillAreaRT.anchorMax = Vector2.one;
        fillAreaRT.sizeDelta = new Vector2(-0.05f, -0.05f); // Padding ligero

        // Relleno rojo
        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(fillArea.transform, false);
        Image fillImage = fillObj.AddComponent<Image>();
        fillImage.color = Color.red;
        RectTransform fillRT = fillObj.GetComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero;
        fillRT.anchorMax = Vector2.one;
        fillRT.sizeDelta = Vector2.zero;

        // Componente Slider
        Slider slider = canvasObj.AddComponent<Slider>();
        slider.targetGraphic = bgImage;
        slider.fillRect = fillRT;
        slider.value = 1;
        slider.interactable = false;

        return slider;
    }

    private static Slider CreateHealthBar(Transform parent, string name, Vector2 anchoredPos, Color fillColor, string labelText)
    {
        // Contenedor
        GameObject sliderObj = new GameObject(name);
        sliderObj.transform.SetParent(parent, false);
        RectTransform rt = sliderObj.AddComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.anchorMin = new Vector2(0.5f, 0); // Anclado abajo en el centro
        rt.anchorMax = new Vector2(0.5f, 0);
        rt.sizeDelta = new Vector2(200, 25);

        Slider slider = sliderObj.AddComponent<Slider>();

        // Fondo
        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(sliderObj.transform, false);
        Image bgImage = bg.AddComponent<Image>();
        bgImage.color = Color.black;
        RectTransform bgRT = bg.GetComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.sizeDelta = Vector2.zero;

        // Área de llenado
        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform fillAreaRT = fillArea.AddComponent<RectTransform>();
        fillAreaRT.anchorMin = Vector2.zero;
        fillAreaRT.anchorMax = Vector2.one;
        fillAreaRT.sizeDelta = new Vector2(-10, 0); // Padding

        // Relleno
        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        Image fillImage = fill.AddComponent<Image>();
        fillImage.color = fillColor;
        RectTransform fillRT = fill.GetComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero;
        fillRT.anchorMax = Vector2.one;
        fillRT.sizeDelta = Vector2.zero;

        slider.targetGraphic = bgImage;
        slider.fillRect = fillRT;
        slider.value = 1;
        slider.interactable = false; // Solo visual

        // Etiqueta de Texto
        GameObject textObj = new GameObject("Label");
        textObj.transform.SetParent(sliderObj.transform, false);
        Text txt = textObj.AddComponent<Text>();
        txt.text = labelText;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        RectTransform textRT = textObj.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.sizeDelta = Vector2.zero;

        return slider;
    }
}
