using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.InputSystem.EnhancedTouch;
using TMPro;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

[RequireComponent(typeof(ARRaycastManager))]
public class TapeMeasure : MonoBehaviour
{
    [Header("Visuals")]
    [SerializeField] private GameObject pointMarkerPrefab;
    [SerializeField] private LineRenderer lineRenderer;

    [Header("UI")]
    [SerializeField] private TMP_Text distanceLabel;
    [SerializeField] private TMP_Text instructionText;

    private ARRaycastManager _raycastManager;
    private static readonly List<ARRaycastHit> s_Hits = new();

    private GameObject _startMarker;
    private GameObject _endMarker;
    private Vector3 _startPoint;

    private enum State { WaitingForStart, WaitingForEnd, Done }
    private State _state = State.WaitingForStart;

    private void Awake()
    {
        _raycastManager = GetComponent<ARRaycastManager>();
        lineRenderer.positionCount = 2;
        lineRenderer.enabled = false;
        distanceLabel.enabled = false;
        SetInstruction("Tap a surface to\nplace the start point.");
    }

    private void OnEnable()  => EnhancedTouchSupport.Enable();
    private void OnDisable() => EnhancedTouchSupport.Disable();

    private void Update()
    {
        if (_state == State.WaitingForEnd)
            UpdateLinePreview();

#if UNITY_EDITOR
        if (UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 mousePos = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
            if (!IsPointerOverUI(mousePos))
                HandleTap(mousePos);
        }
#else
    foreach (var touch in Touch.activeTouches)
    {
        if (touch.phase != UnityEngine.InputSystem.TouchPhase.Began) continue;
        if (IsPointerOverUI(touch.screenPosition)) continue;
        HandleTap(touch.screenPosition);
        break;
    }
#endif
    }

    private void HandleTap(Vector2 screenPos)
    {
        switch (_state)
        {
            case State.WaitingForStart:
                if (TryRaycast(screenPos, out Vector3 start))
                {
                    PlaceStart(start);
                    _state = State.WaitingForEnd;
                    SetInstruction("Tap a second surface to\nplace the end point.");
                }
                break;

            case State.WaitingForEnd:
                if (TryRaycast(screenPos, out Vector3 end))
                {
                    PlaceEnd(end);
                    _state = State.Done;
                    SetInstruction("Tap anywhere to\nstart a new measurement.");
                }
                break;

            case State.Done:
                ClearMeasurement();
                _state = State.WaitingForStart;
                SetInstruction("Tap a surface to\nplace the start point.");
                break;
        }
    }

    private void PlaceStart(Vector3 position)
    {
        _startPoint = position;
        if (_startMarker != null) Destroy(_startMarker);
        _startMarker = Instantiate(pointMarkerPrefab, position, Quaternion.identity);
        lineRenderer.SetPosition(0, position);
        lineRenderer.SetPosition(1, position);
        lineRenderer.enabled = true;
        distanceLabel.enabled = false;
    }

    private void PlaceEnd(Vector3 position)
    {
        if (_endMarker != null) Destroy(_endMarker);
        _endMarker = Instantiate(pointMarkerPrefab, position, Quaternion.identity);
        lineRenderer.SetPosition(1, position);
        ShowDistance(_startPoint, position);
    }

    private void UpdateLinePreview()
    {
        var screenCentre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        if (TryRaycast(screenCentre, out Vector3 previewPos))
        {
            lineRenderer.SetPosition(1, previewPos);
            ShowDistance(_startPoint, previewPos);
        }
    }

    private void ShowDistance(Vector3 from, Vector3 to)
    {
        float metres = Vector3.Distance(from, to);
        distanceLabel.text = $"{metres * 100f:F1} cm";
        distanceLabel.enabled = true;

        Vector3 mid = (from + to) * 0.5f + Vector3.up * 0.04f;
        distanceLabel.transform.position = mid;
        distanceLabel.transform.LookAt(Camera.main.transform);
        distanceLabel.transform.Rotate(0f, 180f, 0f);
    }

    private void ClearMeasurement()
    {
        if (_startMarker != null) Destroy(_startMarker);
        if (_endMarker   != null) Destroy(_endMarker);
        lineRenderer.enabled  = false;
        distanceLabel.enabled = false;
    }

    private bool TryRaycast(Vector2 screenPos, out Vector3 worldPos)
    {
        worldPos = Vector3.zero;
        if (!_raycastManager.Raycast(screenPos, s_Hits, TrackableType.PlaneWithinPolygon))
            return false;
        worldPos = s_Hits[0].pose.position;
        return true;
    }

    private void SetInstruction(string message) => instructionText.text = message;

    private static bool IsPointerOverUI(Vector2 screenPos)
    {
        var ed = new UnityEngine.EventSystems.PointerEventData(
            UnityEngine.EventSystems.EventSystem.current) { position = screenPos };
        var results = new List<UnityEngine.EventSystems.RaycastResult>();
        UnityEngine.EventSystems.EventSystem.current?.RaycastAll(ed, results);
        return results.Count > 0;
    }
}