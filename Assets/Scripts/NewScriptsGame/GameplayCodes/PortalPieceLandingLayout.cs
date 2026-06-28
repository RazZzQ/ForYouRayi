using System.Collections.Generic;
using UnityEngine;

public class PortalPieceLandingLayout : MonoBehaviour
{
    [Header("Directed Landing")]
    [SerializeField] private bool directedLandingEnabled = true;
    [SerializeField, Min(0f)] private float guideStartDelay = 0.9f;
    [SerializeField, Min(0.1f)] private float travelDuration = 1.6f;
    [SerializeField, Min(0f)] private float arcHeight = 3.5f;
    [SerializeField, Min(0f)] private float pieceStagger = 0.12f;

    [Header("Landing Points")]
    [SerializeField] private List<PortalPieceLandingPoint> landingPoints = new();

    public bool DirectedLandingEnabled => directedLandingEnabled;
    public float GuideStartDelay => guideStartDelay;
    public float TravelDuration => travelDuration;
    public float ArcHeight => arcHeight;
    public float PieceStagger => pieceStagger;

    private void Awake()
    {
        RefreshLandingPoints();
    }

    public void RefreshLandingPoints()
    {
        landingPoints.Clear();
        landingPoints.AddRange(GetComponentsInChildren<PortalPieceLandingPoint>(true));
        landingPoints.Sort((a, b) => a.FallbackOrder.CompareTo(b.FallbackOrder));
    }

    public bool TryGetLandingPoint(
        string itemId,
        int fallbackIndex,
        out PortalPieceLandingPoint landingPoint)
    {
        if (!directedLandingEnabled)
        {
            landingPoint = null;
            return false;
        }

        if (landingPoints.Count == 0)
            RefreshLandingPoints();

        for (int i = 0; i < landingPoints.Count; i++)
        {
            PortalPieceLandingPoint candidate = landingPoints[i];
            if (candidate != null && candidate.Matches(itemId))
            {
                landingPoint = candidate;
                return true;
            }
        }

        landingPoint = fallbackIndex >= 0 && fallbackIndex < landingPoints.Count
            ? landingPoints[fallbackIndex]
            : null;
        return landingPoint != null;
    }
}
