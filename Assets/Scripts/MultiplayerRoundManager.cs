using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Sprigen
{
    /// <summary>
    /// Server-owned round state: tracks player eliminations, respawns and the match winner.
    /// Add to the same scene as NetworkManager and MultiplayerPlayerSpawner.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class MultiplayerRoundManager : NetworkBehaviour
    {
        [Header("Round rules")]
        [SerializeField, Min(1)] private int killsToWin = 5;
        [SerializeField, Min(1f)] private float respawnDelay = 3f;
        [SerializeField] private Vector3 respawnOffset = new Vector3(0f, 0f, 1.5f);

        [Header("HUD")]
        [SerializeField] private Text roundStatusText;
        [SerializeField] private Text winnerText;

        private readonly NetworkVariable<int> roundKillsToWin =
            new NetworkVariable<int>(5, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<ulong> winnerClientId =
            new NetworkVariable<ulong>(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> roundFinished =
            new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public static MultiplayerRoundManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public override void OnNetworkSpawn()
        {
            roundKillsToWin.OnValueChanged += OnKillsChanged;
            winnerClientId.OnValueChanged += OnWinnerChanged;
            roundFinished.OnValueChanged += OnRoundStateChanged;

            if (IsServer)
            {
                roundKillsToWin.Value = Mathf.Max(1, killsToWin);
                winnerClientId.Value = ulong.MaxValue;
                roundFinished.Value = false;
            }
            RefreshHud();
        }

        public override void OnNetworkDespawn()
        {
            roundKillsToWin.OnValueChanged -= OnKillsChanged;
            winnerClientId.OnValueChanged -= OnWinnerChanged;
            roundFinished.OnValueChanged -= OnRoundStateChanged;
            if (Instance == this) Instance = null;
        }

        public bool IsRoundFinished => roundFinished.Value;

        /// <summary>Called by the server when a player reaches zero health.</summary>
        public void HandleElimination(ulong defeatedClientId, ulong attackerClientId)
        {
            if (!IsServer || roundFinished.Value) return;

            if (NetworkManager.Singleton == null ||
                !NetworkManager.Singleton.ConnectedClients.TryGetValue(attackerClientId, out var attacker) ||
                attacker.PlayerObject == null)
                return;

            var attackerAvatar = attacker.PlayerObject.GetComponent<MultiplayerPlayerAvatar>();
            if (attackerAvatar == null) return;

            if (attackerAvatar.CurrentScore >= roundKillsToWin.Value)
            {
                winnerClientId.Value = attackerClientId;
                roundFinished.Value = true;
                RefreshHud();
                return;
            }

            StartCoroutine(RespawnAfterDelay(defeatedClientId));
        }

        private System.Collections.IEnumerator RespawnAfterDelay(ulong clientId)
        {
            yield return new WaitForSeconds(respawnDelay);

            if (!IsServer || roundFinished.Value || NetworkManager.Singleton == null)
                yield break;

            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) ||
                client.PlayerObject == null)
                yield break;

            var avatar = client.PlayerObject.GetComponent<MultiplayerPlayerAvatar>();
            if (avatar != null)
                avatar.ServerRespawn(respawnOffset);
        }

        public void RequestRestartRound()
        {
            if (!IsSpawned) return;
            RestartRoundServerRpc();
        }

        [ServerRpc(RequireOwnership = false)]
        private void RestartRoundServerRpc(ServerRpcParams rpcParams = default)
        {
            if (!IsServer) return;

            // Only the host can restart the match.
            if (rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId)
                return;

            winnerClientId.Value = ulong.MaxValue;
            roundFinished.Value = false;

            foreach (var pair in NetworkManager.Singleton.ConnectedClients)
            {
                var avatar = pair.Value.PlayerObject != null
                    ? pair.Value.PlayerObject.GetComponent<MultiplayerPlayerAvatar>()
                    : null;
                if (avatar != null)
                    avatar.ServerResetForNewRound();
            }
            RefreshHud();
        }

        private void OnKillsChanged(int previous, int current) => RefreshHud();
        private void OnRoundStateChanged(bool previous, bool current) => RefreshHud();
        private void OnWinnerChanged(ulong previous, ulong current) => RefreshHud();

        private void RefreshHud()
        {
            if (roundStatusText != null)
                roundStatusText.text = roundFinished.Value
                    ? "Round finished"
                    : "First to " + roundKillsToWin.Value + " eliminations";

            if (winnerText != null)
            {
                if (!roundFinished.Value)
                    winnerText.text = string.Empty;
                else if (winnerClientId.Value == NetworkManager.ServerClientId)
                    winnerText.text = "Host wins!";
                else
                    winnerText.text = "Player " + winnerClientId.Value + " wins!";
            }
        }
    }
}