using TMPro;
using UnityEngine;
using Unity.Cinemachine;

public class PortalPieceTrackerHUD : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Transform player;
    [SerializeField] private CinemachineCamera playerCamera;
    [SerializeField] private World1FlowController world1Flow;
    [SerializeField] private RectTransform directionArrow;
    [SerializeField] private TMP_Text distanceText;
    [SerializeField] private GameObject visualRoot;

    [Header("Tuning")]
    [SerializeField] private float refreshPiecesInterval = 0.5f;
    [SerializeField] private float hideWithinDistance = 4f;
    [SerializeField] private float maxTrackingDistance = 150f;

    private PortalPieceRuntime[] pieces;
    private float nextRefreshTime;

    private void Awake()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (playerCamera == null)
            playerCamera = FindFirstObjectByType<NewPlayerController>() != null
                ? FindFirstObjectByType<NewPlayerController>().GetComponentInChildren<CinemachineCamera>(true)
                : null;
        if (world1Flow == null)
            world1Flow = FindFirstObjectByType<World1FlowController>();
    }

    private void Update()
    {
        if (world1Flow != null && !world1Flow.CanInteractWithPieces)
        {
            SetVisible(false);
            return;
        }

        if (Time.unscaledTime >= nextRefreshTime)
        {
            pieces = FindObjectsByType<PortalPieceRuntime>(FindObjectsSortMode.None);
            nextRefreshTime = Time.unscaledTime + Mathf.Max(0.1f, refreshPiecesInterval);
        }

        PortalPieceRuntime nearest = FindNearestPiece(out float distance);
        if (nearest == null || distance < hideWithinDistance || distance > maxTrackingDistance)
        {
            SetVisible(false);
            return;
        }

        SetVisible(true);
        if (distanceText != null)
            distanceText.text = $"{Mathf.RoundToInt(distance)} m";

        if (directionArrow != null && playerCamera != null)
        {
            Vector3 direction = nearest.transform.position - playerCamera.transform.position;
            direction.y = 0f;
            Vector3 local = playerCamera.transform.InverseTransformDirection(direction.normalized);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            directionArrow.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }
    }

    private PortalPieceRuntime FindNearestPiece(out float nearestDistance)
    {
        nearestDistance = float.MaxValue;
        PortalPieceRuntime nearest = null;
        if (player == null || pieces == null)
            return null;

        foreach (PortalPieceRuntime piece in pieces)
        {
            if (piece == null || !piece.gameObject.activeInHierarchy ||
                piece.State == PortalPieceState.Collected)
                continue;

            float distance = Vector3.Distance(player.position, piece.transform.position);
            if (distance >= nearestDistance)
                continue;

            nearestDistance = distance;
            nearest = piece;
        }

        return nearest;
    }

    private void SetVisible(bool visible)
    {
        SetVisualObjectActive(visualRoot, visible);

        if (directionArrow != null)
            SetVisualObjectActive(directionArrow.gameObject, visible);

        if (distanceText != null)
            SetVisualObjectActive(distanceText.gameObject, visible);
    }

    private void SetVisualObjectActive(GameObject target, bool visible)
    {
        if (target == null)
            return;

        // El controlador debe permanecer activo para poder encontrar y mostrar
        // la siguiente pieza. En la escena, directionArrow comparte este objeto.
        bool wouldDisableController = target == gameObject || transform.IsChildOf(target.transform);
        if (!visible && wouldDisableController)
            return;

        if (target.activeSelf != visible)
            target.SetActive(visible);
    }
}
