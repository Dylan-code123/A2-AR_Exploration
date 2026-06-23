using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using TMPro;

[RequireComponent(typeof(ARPlaneManager))]
public class ScanUI : MonoBehaviour
{
    [SerializeField] private GameObject scanPanel;
    [SerializeField] private TMP_Text scanText;

    private ARPlaneManager _planeManager;

    private void Awake() => _planeManager = GetComponent<ARPlaneManager>();

    private void OnEnable()
    {
        _planeManager.trackablesChanged.AddListener(OnPlanesChanged);
        scanPanel.SetActive(true);
        scanText.text = "Move your phone slowly\nto scan a flat surface...";
    }

    private void OnDisable() => _planeManager.trackablesChanged.RemoveListener(OnPlanesChanged);

    private void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
    {
        foreach (var plane in args.added)
        {
            if (plane.alignment != PlaneAlignment.HorizontalUp) continue;
            scanPanel.SetActive(false);
            enabled = false;
            return;
        }
    }
}