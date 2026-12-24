using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.UI;

namespace Sprigen
{
    /// <summary>
    /// Relay room flow plus a lightweight lobby HUD.
    /// Assign the optional UI fields in the Inspector. Requires Unity Services,
    /// Relay, Netcode for GameObjects, a NetworkManager and UnityTransport.
    /// </summary>
    public class MultiplayerRoomManager : MonoBehaviour
    {
        [Header("Room UI")]
        [SerializeField] private InputField joinCodeInput;
        [SerializeField] private Text joinCodeLabel;
        [SerializeField] private Text statusLabel;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Button leaveButton;
        [SerializeField] private Button copyCodeButton;

        [Header("Lobby HUD")]
        [SerializeField] private Text connectionStateLabel;
        [SerializeField] private Text playerCountLabel;
        [SerializeField, Min(1)] private int maxJoiningPlayers = 1;
        [SerializeField] private string connectionType = "dtls";

        private bool servicesReady;
        private bool busy;
        private string activeJoinCode = string.Empty;
        private NetworkManager subscribedNetworkManager;

        private void Awake()
        {
            if (hostButton != null) hostButton.onClick.AddListener(HostRoom);
            if (joinButton != null) joinButton.onClick.AddListener(JoinRoom);
            if (leaveButton != null) leaveButton.onClick.AddListener(LeaveRoom);
            if (copyCodeButton != null) copyCodeButton.onClick.AddListener(CopyJoinCode);
            RefreshLobbyHud();
        }

        private void OnDestroy()
        {
            if (hostButton != null) hostButton.onClick.RemoveListener(HostRoom);
            if (joinButton != null) joinButton.onClick.RemoveListener(JoinRoom);
            if (leaveButton != null) leaveButton.onClick.RemoveListener(LeaveRoom);
            if (copyCodeButton != null) copyCodeButton.onClick.RemoveListener(CopyJoinCode);
            UnsubscribeNetworkEvents();
        }

        public async void HostRoom()
        {
            if (!CanStart()) return;
            SetBusy(true, "Creating room...");
            try
            {
                await InitializeServices();
                var networkManager = GetNetworkManager();
                var transport = networkManager.GetComponent<UnityTransport>();
                if (transport == null)
                    throw new InvalidOperationException("Add UnityTransport to the NetworkManager.");

                var allocation = await RelayService.Instance.CreateAllocationAsync(maxJoiningPlayers);
                transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, connectionType));
                activeJoinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

                SubscribeNetworkEvents(networkManager);
                if (!networkManager.StartHost())
                    throw new InvalidOperationException("Netcode could not start the host.");

                if (joinCodeLabel != null) joinCodeLabel.text = "Room code: " + activeJoinCode;
                SetStatus("Room created. Share the code with your friend.");
                RefreshLobbyHud();
            }
            catch (Exception exception)
            {
                SetStatus("Could not create room: " + exception.Message);
                Debug.LogException(exception);
            }
            finally { SetBusy(false); }
        }

        public async void JoinRoom()
        {
            if (!CanStart()) return;
            var code = joinCodeInput != null ? joinCodeInput.text.Trim().ToUpperInvariant() : string.Empty;
            if (string.IsNullOrWhiteSpace(code))
            {
                SetStatus("Enter the room code first.");
                return;
            }

            SetBusy(true, "Joining room...");
            try
            {
                await InitializeServices();
                var networkManager = GetNetworkManager();
                var transport = networkManager.GetComponent<UnityTransport>();
                if (transport == null)
                    throw new InvalidOperationException("Add UnityTransport to the NetworkManager.");

                var allocation = await RelayService.Instance.JoinAllocationAsync(code);
                transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, connectionType));

                SubscribeNetworkEvents(networkManager);
                if (!networkManager.StartClient())
                    throw new InvalidOperationException("Netcode could not start the client.");

                activeJoinCode = code;
                if (joinCodeLabel != null) joinCodeLabel.text = "Room code: " + code;
                SetStatus("Connecting to room...");
                RefreshLobbyHud();
            }
            catch (Exception exception)
            {
                SetStatus("Could not join room: " + exception.Message);
                Debug.LogException(exception);
            }
            finally { SetBusy(false); }
        }

        public void LeaveRoom()
        {
            var networkManager = NetworkManager.Singleton;
            UnsubscribeNetworkEvents();
            if (networkManager != null && networkManager.IsListening)
                networkManager.Shutdown();

            activeJoinCode = string.Empty;
            if (joinCodeLabel != null) joinCodeLabel.text = string.Empty;
            SetStatus("Disconnected.");
            RefreshLobbyHud();
        }

        public void CopyJoinCode()
        {
            if (string.IsNullOrEmpty(activeJoinCode))
            {
                SetStatus("There is no room code to copy yet.");
                return;
            }

            GUIUtility.systemCopyBuffer = activeJoinCode;
            SetStatus("Room code copied: " + activeJoinCode);
        }

        private bool CanStart()
        {
            if (busy) return false;
            var networkManager = NetworkManager.Singleton;
            if (networkManager == null)
            {
                SetStatus("Setup error: add a NetworkManager to the scene.");
                return false;
            }
            if (networkManager.IsListening)
            {
                SetStatus("You are already connected. Leave the room first.");
                return false;
            }
            return true;
        }

        private NetworkManager GetNetworkManager()
        {
            var networkManager = NetworkManager.Singleton;
            if (networkManager == null)
                throw new InvalidOperationException("NetworkManager.Singleton is missing.");
            return networkManager;
        }

        private async Task InitializeServices()
        {
            if (!servicesReady)
            {
                await UnityServices.InitializeAsync();
                servicesReady = true;
            }

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        private void SubscribeNetworkEvents(NetworkManager networkManager)
        {
            UnsubscribeNetworkEvents();
            subscribedNetworkManager = networkManager;
            subscribedNetworkManager.OnClientConnectedCallback += OnClientConnected;
            subscribedNetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
        }

        private void UnsubscribeNetworkEvents()
        {
            if (subscribedNetworkManager == null) return;
            subscribedNetworkManager.OnClientConnectedCallback -= OnClientConnected;
            subscribedNetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            subscribedNetworkManager = null;
        }

        private void OnClientConnected(ulong clientId)
        {
            SetStatus(clientId == NetworkManager.Singleton.LocalClientId
                ? "Connected to multiplayer room."
                : "A player joined the room.");
            RefreshLobbyHud();
        }

        private void OnClientDisconnected(ulong clientId)
        {
            SetStatus("A player disconnected.");
            RefreshLobbyHud();
        }

        private void RefreshLobbyHud()
        {
            var networkManager = NetworkManager.Singleton;
            bool listening = networkManager != null && networkManager.IsListening;
            int playerCount = listening ? networkManager.ConnectedClientsIds.Count : 0;

            if (connectionStateLabel != null)
                connectionStateLabel.text = listening
                    ? (networkManager.IsHost ? "Room active (Host)" : "Connected")
                    : "Not connected";

            if (playerCountLabel != null)
                playerCountLabel.text = "Players: " + playerCount + "/" + (maxJoiningPlayers + 1);

            if (leaveButton != null) leaveButton.interactable = listening;
            if (copyCodeButton != null) copyCodeButton.interactable = !string.IsNullOrEmpty(activeJoinCode);
        }

        private void SetBusy(bool value, string message = null)
        {
            busy = value;
            if (hostButton != null) hostButton.interactable = !value;
            if (joinButton != null) joinButton.interactable = !value;
            if (leaveButton != null) leaveButton.interactable = !value &&
                NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
            if (!string.IsNullOrEmpty(message)) SetStatus(message);
        }

        private void SetStatus(string message)
        {
            if (statusLabel != null) statusLabel.text = message;
            Debug.Log("[Sprigen Multiplayer] " + message);
        }
    }
}