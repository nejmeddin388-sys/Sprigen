using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace Sprigen
{
    /// <summary>
    /// Lets the player place a game arena on a detected AR plane.
    /// Add this to a scene object alongside an ARRaycastManager reference.
    /// </summary>
    public class ARPlacementController : MonoBehaviour
    {
        [SerializeField] private ARRaycastManager raycastManager;
        [SerializeField] private GameObject arenaPrefab;
        [SerializeField] private Camera arCamera;
        [SerializeField] private bool allowRepositioning = true;
        [SerializeField] private bool hidePlanesAfterPlacement = true;

        private static readonly List<ARRaycastHit> Hits = new List<ARRaycastHit>();
        private GameObject placedArena;

        public bool IsArenaPlaced => placedArena != null;
        public Transform ArenaTransform => placedArena != null ? placedArena.transform : null;

        private void Awake()
        {
            if (arCamera == null)
                arCamera = Camera.main;

            if (raycastManager == null)
                raycastManager = FindObjectOfType<ARRaycastManager>();

            if (raycastManager == null)
                Debug.LogError("ARPlacementController needs an ARRaycastManager in the scene.");

            if (arenaPrefab == null)
                Debug.LogError("Assign an arena prefab to ARPlacementController.");
        }

        private void Update()
        {
            if (raycastManager == null || arenaPrefab == null || Input.touchCount == 0)
                return;

            Touch touch = Input.GetTouch(0);
            if (touch.phase != TouchPhase.Began || IsTouchOverUI(touch.fingerId))
                return;

            if (placedArena != null && !allowRepositioning)
                return;

            if (!raycastManager.Raycast(touch.position, Hits, TrackableType.PlaneWithinPolygon))
                return;

            Pose pose = Hits[0].pose;
            if (placedArena == null)
            {
                placedArena = Instantiate(arenaPrefab, pose.position, pose.rotation);
                Debug.Log("Sprigen AR arena placed.");
            }
            else
            {
                placedArena.transform.SetPositionAndRotation(pose.position, pose.rotation);
            }

            if (hidePlanesAfterPlacement)
                SetPlaneDetectionVisuals(false);
        }

        public void ResetPlacement()
        {
            if (placedArena != null)
                Destroy(placedArena);

            placedArena = null;
            SetPlaneDetectionVisuals(true);
        }

        private void SetPlaneDetectionVisuals(bool visible)
        {
            ARPlaneManager planeManager = FindObjectOfType<ARPlaneManager>();
            if (planeManager == null)
                return;

            foreach (ARPlane plane in planeManager.trackables)
            {
                Renderer[] renderers = plane.GetComponentsInChildren<Renderer>(true);
                foreach (Renderer planeRenderer in renderers)
                    planeRenderer.enabled = visible;
            }
        }

        private static bool IsTouchOverUI(int fingerId)
        {
            return EventSystem.current != null &&
                   EventSystem.current.IsPointerOverGameObject(fingerId);
        }
    }
}