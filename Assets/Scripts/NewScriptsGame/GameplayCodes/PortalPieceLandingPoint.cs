using UnityEngine;

public class PortalPieceLandingPoint : MonoBehaviour
{
    [SerializeField] private string itemId;
    [SerializeField, Min(0)] private int fallbackOrder;
    [SerializeField] private float heightOffset = 0.08f;

    public string ItemId => itemId;
    public int FallbackOrder => fallbackOrder;
    public Vector3 LandingPosition => transform.position + Vector3.up * heightOffset;
    public Quaternion LandingRotation => transform.rotation;

    public bool Matches(string candidateItemId)
    {
        return !string.IsNullOrWhiteSpace(itemId) &&
               string.Equals(itemId, candidateItemId, System.StringComparison.OrdinalIgnoreCase);
    }

    public void Configure(string newItemId, int order)
    {
        itemId = newItemId;
        fallbackOrder = Mathf.Max(0, order);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.9f);
        Vector3 position = LandingPosition;
        Gizmos.DrawWireSphere(position, 0.45f);
        Gizmos.DrawLine(position, position + transform.forward * 1.2f);
    }
}
