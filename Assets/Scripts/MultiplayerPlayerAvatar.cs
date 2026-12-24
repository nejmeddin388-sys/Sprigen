using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Sprigen
{
    /// <summary>
    /// Represents a remote player in arena-local coordinates.
    /// Each device maps the shared coordinates through its own placed AR arena.
    /// Both players must place/align their arena to the same physical origin and rotation.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class MultiplayerPlayerAvatar : NetworkBehaviour
    {
        [SerializeField] private ARPlacementController arenaPlacement;
        [SerializeField] private Transform localCamera;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private float sendRate = 15f;
        [SerializeField] private float remotePoseSmoothTime = 0.08f;
        [SerializeField] private Vector3 cameraForwardOffset = new Vector3(0f, 0f, 1.5f);
        [Header("Multiplayer combat HUD")]
        [SerializeField] private int startingHealth = 100;
        [SerializeField] private Text healthLabel;
        [SerializeField] private Text scoreLabel;
        [SerializeField] private Slider healthSlider;
        [Header("Server-side hit validation")]
        [SerializeField] private float maximumHitDistance = 20f;
        [SerializeField] private float minimumHitInterval = 0.25f;
        private readonly Dictionary<ulong, float> lastHitTimeByClient = new Dictionary<ulong, float>();

        private readonly NetworkVariable<int> health =
            new NetworkVariable<int>(100, NetworkVariableReadPermission.Everyone,
                NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> score =
            new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone,
                NetworkVariableWritePermission.Server);
        private bool defeated;
        [Header("Player skins")]
        [SerializeField] private GameObject[] skinVisuals;
        private readonly NetworkVariable<int> selectedSkin = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<Vector3> arenaLocalPosition =
            new NetworkVariable<Vector3>(Vector3.zero, NetworkVariableReadPermission.Everyone,
                NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<float> arenaLocalYaw =
            new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone,
                NetworkVariableWritePermission.Owner);

        private float sendTimer;
        private Vector3 remotePositionVelocity;
        private Renderer[] cachedRenderers;

        public void ConfigureLocalReferences(ARPlacementController placement, Transform cameraTransform)
        {
            arenaPlacement = placement;
            localCamera = cameraTransform;
        }

        private void Awake()
        {
            if (visualRoot == null) visualRoot = gameObject;
            cachedRenderers = visualRoot.GetComponentsInChildren<Renderer>(true);
        }

        public override void OnNetworkSpawn()
        {
            if (arenaPlacement == null)
                arenaPlacement = FindObjectOfType<ARPlacementController>();

            if (IsServer)
                health.Value = Mathf.Max(1, startingHealth);

            selectedSkin.OnValueChanged += OnSkinChanged;
            health.OnValueChanged += OnHealthChanged;
            score.OnValueChanged += OnScoreChanged;
            arenaLocalPosition.OnValueChanged += OnPoseChanged;
            RefreshCombatHud();
            ApplySkin(selectedSkin.Value);
            arenaLocalYaw.OnValueChanged += OnYawChanged;
            if (IsOwner) RequestSkinServerRpc(MultiplayerSkinSelector.SelectedSkinIndex);

            if (IsOwner)
            {
                if (localCamera == null && Camera.main != null)
                    localCamera = Camera.main.transform;

                // Do not render the local player's own remote-avatar model.
                SetVisualsVisible(false);
            }
            else
            {
                SetVisualsVisible(true);
                ApplyNetworkPose();
            }
        }

        public override void OnNetworkDespawn()
        {
            selectedSkin.OnValueChanged -= OnSkinChanged;
            health.OnValueChanged -= OnHealthChanged;
            score.OnValueChanged -= OnScoreChanged;
            arenaLocalPosition.OnValueChanged -= OnPoseChanged;
            arenaLocalYaw.OnValueChanged -= OnYawChanged;
        }


        [ServerRpc]
        private void RequestSkinServerRpc(int skinIndex)
        {
            int count = skinVisuals == null ? 0 : skinVisuals.Length;
            if (count <= 0) return;
            selectedSkin.Value = Mathf.Clamp(skinIndex, 0, count - 1);
        }

        private void OnSkinChanged(int previous, int current) => ApplySkin(current);

        private void ApplySkin(int index)
        {
            if (skinVisuals == null || skinVisuals.Length == 0) return;
            int safeIndex = Mathf.Clamp(index, 0, skinVisuals.Length - 1);
            for (int i = 0; i < skinVisuals.Length; i++)
                if (skinVisuals[i] != null)
                    skinVisuals[i].SetActive(i == safeIndex);
            cachedRenderers = visualRoot != null
                ? visualRoot.GetComponentsInChildren<Renderer>(true) : null;
            if (IsOwner) SetVisualsVisible(false);
        }

        public int CurrentHealth => health.Value;
        public int CurrentScore => score.Value;

        /// <summary>Call on the hit avatar; the server applies health and score changes.</summary>
        public void RequestDamage(int amount)
        {
            if (!IsSpawned || amount <= 0) return;
            ApplyDamageServerRpc(amount);
        }

        [ServerRpc(RequireOwnership = false)]
        private void ApplyDamageServerRpc(int amount, ServerRpcParams rpcParams = default)
        {
            if (amount <= 0 || health.Value <= 0 || defeated) return;

            ulong attackerId = rpcParams.Receive.SenderClientId;
            if (attackerId == OwnerClientId || NetworkManager.Singleton == null) return;

            // Only a connected player with a live avatar may deal damage.
            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(attackerId, out var attackerClient) ||
                attackerClient.PlayerObject == null) return;

            var attackerAvatar = attackerClient.PlayerObject.GetComponent<MultiplayerPlayerAvatar>();
            if (attackerAvatar == null || attackerAvatar.defeated || attackerAvatar.health.Value <= 0) return;

            // Basic server-side distance and fire-rate checks.
            float maxDistance = Mathf.Max(1f, maximumHitDistance);
            if (Vector3.Distance(attackerClient.PlayerObject.transform.position, transform.position) > maxDistance)
                return;

            float now = Time.unscaledTime;
            float interval = Mathf.Max(0.05f, minimumHitInterval);
            if (lastHitTimeByClient.TryGetValue(attackerId, out float lastHit) &&
                now - lastHit < interval) return;

            lastHitTimeByClient[attackerId] = now;
            health.Value = Mathf.Max(0, health.Value - Mathf.Clamp(amount, 1, 25));

            if (health.Value == 0 && !defeated)
            {
                defeated = true;
                if (NetworkManager.Singleton != null &&
                    NetworkManager.Singleton.ConnectedClients.TryGetValue(attackerId, out var attacker) &&
                    attacker.PlayerObject != null)
                {
                    var attackerAvatar = attacker.PlayerObject.GetComponent<MultiplayerPlayerAvatar>();
                    if (attackerAvatar != null)
                    {
                        attackerAvatar.AddScoreServer(1);
                        if (MultiplayerRoundManager.Instance != null)
                            MultiplayerRoundManager.Instance.HandleElimination(OwnerClientId, attackerId);
                    }
                }
            }
        }

        private void AddScoreServer(int points)
        {
            if (IsServer && points > 0)
                score.Value += points;
        }

        public void ServerRespawn(Vector3 worldOffset)
        {
            if (!IsServer) return;
            defeated = false;
            health.Value = Mathf.Max(1, startingHealth);
            transform.position += worldOffset;
            RefreshCombatHud();
        }

        public void ServerResetForNewRound()
        {
            if (!IsServer) return;
            defeated = false;
            health.Value = Mathf.Max(1, startingHealth);
            score.Value = 0;
            RefreshCombatHud();
        }

        private void OnHealthChanged(int previous, int current) => RefreshCombatHud();
        private void OnScoreChanged(int previous, int current) => RefreshCombatHud();

        private void RefreshCombatHud()
        {
            if (healthLabel != null)
                healthLabel.text = "HP: " + health.Value;
            if (scoreLabel != null)
                scoreLabel.text = "Score: " + score.Value;
            if (healthSlider != null)
            {
                healthSlider.minValue = 0;
                healthSlider.maxValue = Mathf.Max(1, startingHealth);
                healthSlider.value = health.Value;
            }
        }

        private void Update()
        {
            RefreshCombatHud();
            if (IsOwner)
            {
                sendTimer -= Time.deltaTime;
                if (sendTimer <= 0f)
                {
                    sendTimer = 1f / Mathf.Max(1f, sendRate);
                    PublishLocalPose();
                }
            }
            else
            {
                ApplyNetworkPose();
            }
        }

        private void PublishLocalPose()
        {
            if (localCamera == null || arenaPlacement == null || !arenaPlacement.IsArenaPlaced)
                return;

            Transform arena = arenaPlacement.ArenaTransform;
            if (arena == null) return;

            Vector3 cameraPosition = localCamera.position +
                localCamera.TransformDirection(cameraForwardOffset);

            arenaLocalPosition.Value = arena.InverseTransformPoint(cameraPosition);
            Vector3 forward = Vector3.ProjectOnPlane(localCamera.forward, arena.up);
            if (forward.sqrMagnitude > 0.001f)
            {
                Quaternion relativeRotation = Quaternion.Inverse(arena.rotation) *
                    Quaternion.LookRotation(forward, arena.up);
                arenaLocalYaw.Value = relativeRotation.eulerAngles.y;
            }
        }

        private void ApplyNetworkPose()
        {
            if (arenaPlacement == null || !arenaPlacement.IsArenaPlaced)
                return;

            Transform arena = arenaPlacement.ArenaTransform;
            if (arena == null) return;

            Vector3 targetPosition = arena.TransformPoint(arenaLocalPosition.Value);
            Quaternion targetRotation = arena.rotation * Quaternion.Euler(0f, arenaLocalYaw.Value, 0f);
            float smoothTime = Mathf.Max(0.01f, remotePoseSmoothTime);
            transform.position = Vector3.SmoothDamp(
                transform.position, targetPosition, ref remotePositionVelocity, smoothTime);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, targetRotation, 1f - Mathf.Exp(-Time.deltaTime / smoothTime));
        }

        private void OnPoseChanged(Vector3 previous, Vector3 current) => ApplyNetworkPose();
        private void OnYawChanged(float previous, float current) => ApplyNetworkPose();

        private void SetVisualsVisible(bool visible)
        {
            if (cachedRenderers == null) return;
            foreach (Renderer item in cachedRenderers)
                if (item != null) item.enabled = visible;
        }
    }
}