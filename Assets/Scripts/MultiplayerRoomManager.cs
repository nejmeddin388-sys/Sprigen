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
    /// Two-player online connection using Unity Relay + Netcode for GameObjects.
    /// Requires com.unity.services.multiplayer and com.unity.netcode.gameobjects.
    /// Add a NetworkManager with UnityTransport to the scene and assign the UI fields.
    /// </summary>
    public class MultiplayerRoomManager : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private InputField joinCodeInput;
        [SerializeField] private Text joinCodeLabel;
        [SerializeField] private Text statusLabel;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;

        [Header("Room")]
        [SerializeField, Min(1)] private int maxJoiningPlayers = 1;
        [SerializeField] private string connectionType = "dtls";

        private bool servicesReady;
        private bool busy;

        private void Awake()
        {
            if (hostButton != null) hostButton.onClick.AddListener(HostRoom);
            if (joinButton != null) joinButton.onClick.AddListener(JoinRoom);
        }

        private void OnDestroy()
        {
            if (hostButton != null) hostButton.onClick.RemoveListener(HostRoom);
            if (joinButton != null) joinButton.onClick.RemoveListener(JoinRoom);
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
                var code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

                if (!networkManager.StartHost())
                    throw new InvalidOperationException("Netcode could not start the host.");

                if (joinCodeLabel != null) joinCodeLabel.text = "Room code: " + code;
                SetStatus("Room created. Share the code with your friend.");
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

                if (!networkManager.StartClient())
                    throw new InvalidOperationException("Netcode could not start the client.");

                SetStatus("Connecting to room...");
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
            if (networkManager != null && networkManager.IsListening)
                networkManager.Shutdown();

            if (joinCodeLabel != null) joinCodeLabel.text = string.Empty;
            SetStatus("Disconnected.");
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

        private void SetBusy(bool value, string message = null)
        {
            busy = value;
            if (hostButton != null) hostButton.interactable = !value;
            if (joinButton != null) joinButton.interactable = !value;
            if (!string.IsNullOrEmpty(message)) SetStatus(message);
        }

        private void SetStatus(string message)
        {
            if (statusLabel != null) statusLabel.text = message;
            Debug.Log("[Sprigen Multiplayer] " + message);
        }
    }
}