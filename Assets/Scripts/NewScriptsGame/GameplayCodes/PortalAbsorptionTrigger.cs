using UnityEngine;

public class PortalAbsorptionTrigger : MonoBehaviour
{
    [SerializeField] private PortalAbsorptionSequence absorptionSequence;
    [SerializeField] private bool onlyWhenPortalActive = true;
    [SerializeField] private PortalRebuildSequence rebuildSequence;
    [SerializeField] private string playerTag = "Player";

    private bool used;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;
    }

    private void Awake()
    {
        if (absorptionSequence == null)
            absorptionSequence = GetComponentInParent<PortalAbsorptionSequence>();

        if (rebuildSequence == null)
            rebuildSequence = GetComponentInParent<PortalRebuildSequence>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (used) return;
        if (!other.CompareTag(playerTag)) return;
        if (onlyWhenPortalActive && rebuildSequence != null && !rebuildSequence.IsActive) return;
        if (absorptionSequence == null) return;

        used = true;
        absorptionSequence.Begin(other.transform);
    }
}
