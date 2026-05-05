using UnityEngine;
using FishNet.Object;
using FishNet.Connection;

public class MyPlayerSpawner : NetworkBehaviour
{
    public override void OnStartServer()
    {
        base.NetworkManager.SceneManager.OnClientLoadedStartScenes += SceneManager_OnClientLoadedStartScenes;
    }

    private void SceneManager_OnClientLoadedStartScenes(NetworkConnection conn, bool asServer)
    {
        if (!asServer) return;
        
        // Cargar desde Resources para evadir completamente los bugs de serialización de Unity
        GameObject prefabGo = Resources.Load<GameObject>("StellarWitch");
        if (prefabGo != null)
        {
            NetworkObject prefabNob = prefabGo.GetComponent<NetworkObject>();
            if (prefabNob != null)
            {
                NetworkObject nob = Instantiate(prefabNob);
                base.NetworkManager.ServerManager.Spawn(nob, conn);
                return;
            }
        }
        Debug.LogError("MyPlayerSpawner: No se encontró la bruja en Resources o no tiene NetworkObject.");
    }
}
