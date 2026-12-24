using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour {
    [SerializeField]
    float pivotHeightAboveTerrain = 1f;

    [SerializeField]
    float minDistance = 4f;

    [SerializeField]
    float maxDistance = 24f;

    [SerializeField]
    float zoomSpeed = 0.2f;

    [SerializeField]
    float rotateSpeed = 0.5f;

    [SerializeField]
    float minPitch = 12f;

    [SerializeField]
    float maxPitch = 78f;

    Vector3 pivot;
    Vector3 defaultPosition;
    Quaternion defaultRotation;
    float yaw;
    float pitch;
    float distance;
    bool orbitActive;

    void Awake() {
        pivot = BattlePivot();
        defaultPosition = transform.position;
        defaultRotation = transform.rotation;
    }

    void Update() {
        if (Mouse.current == null) {
            return;
        }

        if (IsPointerOverUi()) {
            return;
        }

        bool changed = false;
        float scroll = Mouse.current.scroll.ReadValue().y;
        if (scroll != 0f) {
            if (!orbitActive) {
                BeginOrbit();
            }

            distance = Mathf.Clamp(distance - scroll * zoomSpeed, minDistance, maxDistance);
            changed = true;
        }

        if (Mouse.current.rightButton.isPressed) {
            if (!orbitActive) {
                BeginOrbit();
            }

            Vector2 delta = Mouse.current.delta.ReadValue();
            yaw += delta.x * rotateSpeed;
            pitch = Mathf.Clamp(pitch - delta.y * rotateSpeed, minPitch, maxPitch);
            changed = true;
        }

        if (changed) {
            ApplyTransform();
        }
    }

    void BeginOrbit() {
        orbitActive = true;
        pivot = BattlePivot();
        transform.SetPositionAndRotation(defaultPosition, defaultRotation);
        SyncFromTransform();
    }

    void SyncFromTransform() {
        Vector3 offset = transform.position - pivot;
        distance = Mathf.Clamp(offset.magnitude, minDistance, maxDistance);
        if (distance < 0.001f) {
            yaw = transform.eulerAngles.y;
            pitch = transform.eulerAngles.x;
            return;
        }

        pitch = Mathf.Asin(Mathf.Clamp(offset.y / distance, -1f, 1f)) * Mathf.Rad2Deg;
        yaw = Mathf.Atan2(-offset.x, -offset.z) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    void ApplyTransform() {
        Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 position = pivot + orbit * (Vector3.back * distance);
        transform.SetPositionAndRotation(position, Quaternion.LookRotation(pivot - position, Vector3.up));
    }

    Vector3 BattlePivot() {
        float y = GridHelper.GetTerrainHeight(0f, 0f) + pivotHeightAboveTerrain;
        return new Vector3(0f, y, 0f);
    }

    static bool IsPointerOverUi() {
        if (EventSystem.current == null || Pointer.current == null)
            return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current) {
            position = Pointer.current.position.ReadValue(),
        };
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        return results.Count > 0;
    }
}