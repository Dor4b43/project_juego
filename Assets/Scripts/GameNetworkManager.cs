using System.Collections.Generic;
using UnityEngine;
using FishNet;
using FishNet.Managing;
using FishNet.Object;
using FishNet.Transporting;
using FishNet.Connection;

/// <summary>
/// Gestor central de multijugador para StellarWitch.
/// </summary>
public class GameNetworkManager : MonoBehaviour
{
    [Header("Spawn Points")]
    public Transform spawnPoint0;
    public Transform spawnPoint1;

    [Header("Prefab NetworkPlayer")]
    public GameObject networkPlayerPrefab;

    [Header("Prefab NetworkEnemy")]
    public GameObject networkEnemyPrefab;

    private NetworkManager _nm;
    private readonly Dictionary<int, int> _connectionSlot = new Dictionary<int, int>();

    void Awake()
    {
        KillAllSinglePlayerObjects();
    }

    void Start()
    {
        _nm = InstanceFinder.NetworkManager;
        if (_nm == null) _nm = FindObjectOfType<NetworkManager>();
        
        if (_nm == null)
        {
            Debug.LogError("[Net] FishNet NetworkManager no encontrado.");
            return;
        }

        _nm.SceneManager.OnClientLoadedStartScenes += OnClientLoadedStartScenes;
        _nm.ServerManager.OnServerConnectionState  += OnServerState;
        _nm.ServerManager.OnRemoteConnectionState  += OnRemoteClient;
        
        AutoStart();
    }

    void OnDestroy()
    {
        if (_nm == null) return;
        _nm.SceneManager.OnClientLoadedStartScenes -= OnClientLoadedStartScenes;
        _nm.ServerManager.OnServerConnectionState  -= OnServerState;
        _nm.ServerManager.OnRemoteConnectionState  -= OnRemoteClient;
    }

    void KillAllSinglePlayerObjects()
    {
        PlayerController[] singlePlayerControllers = FindObjectsOfType<PlayerController>(true);
        foreach (var pc in singlePlayerControllers)
        {
            // Solo desactivamos los que están en la escena nativa (los spawneados tendrán NetworkObject activo)
            NetworkObject nob = pc.GetComponent<NetworkObject>();
            if (nob == null || !nob.IsSpawned)
            {
                Debug.Log($"[Net] Desactivando jugador single-player nativo: '{pc.gameObject.name}'");
                pc.gameObject.SetActive(false);
            }
        }
    }

    void AutoStart()
    {
        string mode = PlayerPrefs.GetString(NetworkMenuController.PREFS_MODE_KEY, "");
        if (string.IsNullOrEmpty(mode)) return;

        string ip = PlayerPrefs.GetString(NetworkMenuController.PREFS_IP_KEY, "127.0.0.1");
        PlayerPrefs.DeleteKey(NetworkMenuController.PREFS_MODE_KEY);

        var tugboat = _nm.TransportManager.Transport as FishNet.Transporting.Tugboat.Tugboat;
        if (tugboat != null) tugboat.SetClientAddress(ip);

        if (mode == "host") StartHost();
        else                StartClient();
    }

    private void OnServerState(ServerConnectionStateArgs args)
    {
        if (args.ConnectionState == LocalConnectionState.Started)
        {
            _connectionSlot.Clear();
            SpawnEnemy();
        }
        else if (args.ConnectionState == LocalConnectionState.Stopped)
        {
            _connectionSlot.Clear();
        }
    }

    void SpawnEnemy()
    {
        if (networkEnemyPrefab == null) return;
        
        GameObject go = Instantiate(networkEnemyPrefab, new Vector3(0, 0, 8), Quaternion.identity);
        NetworkObject nob = go.GetComponent<NetworkObject>();
        if (nob != null)
        {
            InstanceFinder.ServerManager.Spawn(nob);
            Debug.Log("[Net] 🤖 Robot Enemigo spawneado en el servidor.");
        }
    }

    private void OnRemoteClient(NetworkConnection conn, RemoteConnectionStateArgs args)
    {
        if (args.ConnectionState == RemoteConnectionState.Stopped && conn != null)
            _connectionSlot.Remove(conn.ClientId);
    }

    private void OnClientLoadedStartScenes(NetworkConnection conn, bool asServer)
    {
        if (!asServer) return;
        if (conn == null || !conn.IsActive) return;
        if (_connectionSlot.ContainsKey(conn.ClientId)) return;

        int slot = AssignFreeSlot(conn.ClientId);
        SpawnPlayer(conn, slot);
    }

    int AssignFreeSlot(int clientId)
    {
        bool s0 = false, s1 = false;
        foreach (var v in _connectionSlot.Values)
        {
            if (v == 0) s0 = true;
            else if (v == 1) s1 = true;
        }

        int slot = !s0 ? 0 : (!s1 ? 1 : _connectionSlot.Count);
        _connectionSlot[clientId] = slot;
        return slot;
    }

    void SpawnPlayer(NetworkConnection conn, int idx)
    {
        if (networkPlayerPrefab == null)
        {
            // Si no está asignado explícitamente, intentar usar el de Resources
            GameObject resObj = Resources.Load<GameObject>("StellarWitch");
            if (resObj != null) networkPlayerPrefab = resObj;
            else
            {
                Debug.LogError("[Net] networkPlayerPrefab no asignado y no encontrado en Resources.");
                return;
            }
        }

        Transform st  = idx == 0 ? spawnPoint0 : spawnPoint1;
        Vector3 pos   = st != null ? st.position : new Vector3(idx * 5f, 1f, 0f);
        Quaternion rot = st != null ? st.rotation : Quaternion.identity;

        GameObject go = Instantiate(networkPlayerPrefab, pos, rot);
        NetworkObject nob = go.GetComponent<NetworkObject>();

        if (nob == null)
        {
            Debug.LogError("[Net] El prefab NetworkPlayer no tiene NetworkObject.");
            Destroy(go);
            _connectionSlot.Remove(conn.ClientId);
            return;
        }

        InstanceFinder.ServerManager.Spawn(nob, conn);

        RobotAI[] robots = FindObjectsOfType<RobotAI>();
        foreach(var robot in robots)
        {
            if (robot.target == null)
                robot.target = go.transform;
        }

        Debug.Log($"[Net] ✅ Jugador {idx} spawneado para ClientId={conn.ClientId} en {pos}");
    }

    public void StartHost()
    {
        _connectionSlot.Clear();
        _nm.ServerManager.StartConnection();
        _nm.ClientManager.StartConnection();
    }

    public void StartClient()
    {
        _nm.ClientManager.StartConnection();
    }

    public void Disconnect()
    {
        _connectionSlot.Clear();
        if (InstanceFinder.IsServerStarted) _nm.ServerManager.StopConnection(true);
        if (InstanceFinder.IsClientStarted) _nm.ClientManager.StopConnection();
    }
}
