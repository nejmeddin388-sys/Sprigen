using Unity.Netcode;
using UnityEngine;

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
        [SerializeField] private Vector3 cameraForwardOffset = new Vector3(0f, 0f, 1.5f);

        private readonly NetworkVariable<Vector3> arenaLocalPosition =
            new NetworkVariable<Vector3>(Vector3.zero, NetworkVariableReadPermission.Everyone,
                NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<float> arenaLocalYaw =
            new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone,
                NetworkVariableWritePermission.Owner);

        private float sendTimer;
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

            arenaLocalPosition.OnValueChanged += OnPoseChanged;
            arenaLocalYaw.OnValueChanged += OnYawChanged;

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
            arenaLocalPosition.OnValueChanged -= OnPoseChanged;
            arenaLocalYaw.OnValueChanged -= OnYawChanged;
        }

        private void Update()
        {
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

            transform.position = arena.TransformPoint(arenaLocalPosition.Value);
            transform.rotation = arena.rotation * Quaternion.Euler(0f, arenaLocalYaw.Value, 0f);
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