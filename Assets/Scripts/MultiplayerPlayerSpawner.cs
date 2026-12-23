using Unity.Netcode;
using UnityEngine;

namespace Sprigen
{
    /// <summary>
    /// Spawns one networked avatar for every connected client.
    /// Place this on a scene object and assign a registered player prefab.
    /// </summary>
    public class MultiplayerPlayerSpawner : MonoBehaviour
    {
        [SerializeField] private NetworkManager networkManager;
        [SerializeField] private GameObject playerAvatarPrefab;
        [SerializeField] private ARPlacementController arenaPlacement;

        private void Awake()
        {
            if (networkManager == null)
                networkManager = NetworkManager.Singleton;

            if (networkManager == null)
            {
                Debug.LogError("MultiplayerPlayerSpawner needs a NetworkManager.");
                enabled = false;
                return;
            }

            networkManager.OnServerStarted += HandleServerStarted;
            networkManager.OnClientConnectedCallback += HandleClientConnected;
            networkManager.OnServerStopped += HandleServerStopped;
        }

        private void OnDestroy()
        {
            if (networkManager == null) return;
            networkManager.OnServerStarted -= HandleServerStarted;
            networkManager.OnClientConnectedCallback -= HandleClientConnected;
            networkManager.OnServerStopped -= HandleServerStopped;
        }

        private void HandleServerStarted()
        {
            if (!networkManager.IsServer) return;

            foreach (ulong clientId in networkManager.ConnectedClientsIds)
                SpawnForClient(clientId);
        }

        private void HandleClientConnected(ulong clientId)
        {
            if (networkManager.IsServer)
                SpawnForClient(clientId);
        }

        private void HandleServerStopped(bool wasHost)
        {
            // NGO despawns spawned NetworkObjects as the session shuts down.
        }

        private void SpawnForClient(ulong clientId)
        {
            if (!networkManager.IsServer || playerAvatarPrefab == null) return;

            if (networkManager.ConnectedClients.TryGetValue(clientId, out var client) &&
                client.PlayerObject != null)
                return;

            GameObject instance = Instantiate(playerAvatarPrefab);
            var avatar = instance.GetComponent<MultiplayerPlayerAvatar>();
            if (avatar == null)
            {
                Debug.LogError("Player avatar prefab needs MultiplayerPlayerAvatar.");
                Destroy(instance);
                return;
            }

            avatar.ConfigureLocalReferences(arenaPlacement, Camera.main != null ? Camera.main.transform : null);

            var networkObject = instance.GetComponent<NetworkObject>();
            if (networkObject == null)
            {
                Debug.LogError("Player avatar prefab needs NetworkObject.");
                Destroy(instance);
                return;
            }

            networkObject.SpawnAsPlayerObject(clientId, true);
        }
    }
}