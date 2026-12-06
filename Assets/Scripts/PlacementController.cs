using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Mendeteksi ketukan layar dan mengubahnya menjadi titik di lantai.
public class PlacementController : MonoBehaviour
{
    public static PlacementController Instance { get; private set; }

    public bool AddModeActive;                 // diatur oleh DemoUI
    public Action<Vector3> OnFloorPointPicked; // dipanggil saat lantai diketuk

    ARRaycastManager raycastManager;
    readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();

    void Awake()
    {
        Instance = this;
        raycastManager = FindAnyObjectByType<ARRaycastManager>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (!AddModeActive || raycastManager == null) return;
        if (!TryGetTap(out Vector2 screenPos)) return;
        if (DemoUI.IsPointerOverUI(screenPos)) return;

        if (raycastManager != null && raycastManager.Raycast(screenPos, hits, TrackableType.PlaneWithinPolygon))
        {
            foreach (var hit in hits)
            {
                // hanya terima bidang horizontal menghadap atas (lantai)
                if (hit.trackable is ARPlane plane && plane.alignment == PlaneAlignment.HorizontalUp)
                {
                    OnFloorPointPicked?.Invoke(hit.pose.position);
                    return;
                }
            }
        }
    }

    static bool TryGetTap(out Vector2 pos)
    {
        pos = default;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pos = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pos = Mouse.current.position.ReadValue();
            return true;
        }
        return false;
    }
}
