using UnityEngine;

public class PortalDrop : MonoBehaviour
{
    [Header("Drop")]
    public float fallSpeed = 18f;
    public float impactDistance = 0.2f;

    [Header("On Impact")]
    public PortalPiece[] piecesToScatter; // referencia a piezas (hijas o prefabs)
    public float scatterForce = 10f;
    public float scatterRadius = 4f;
    public float upModifier = 0.7f;

    [Header("Cleanup")]
    public GameObject dropVisualRoot; // el “portal que cae” (se destruye al impactar)
    public float destroyDropAfter = 0.2f;

    private Vector3 target;
    private bool dropping;

    public void BeginDrop(Vector3 impactPoint)
    {
        target = impactPoint;
        dropping = true;
    }

    private void Update()
    {
        if (!dropping) return;

        transform.position = Vector3.MoveTowards(transform.position, target, fallSpeed * Time.deltaTime);

        if (Vector3.Distance(transform.position, target) <= impactDistance)
        {
            dropping = false;
            Impact();
        }
    }

    private void Impact()
    {
        // Suelta piezas
        foreach (var p in piecesToScatter)
        {
            if (p == null) continue;

            // Si es hija, la sueltas al mundo
            p.transform.SetParent(null, true);
            p.gameObject.SetActive(true);

            p.ScatterFrom(target, scatterForce, scatterRadius, upModifier);
        }

        if (dropVisualRoot != null) dropVisualRoot.SetActive(false);
        Destroy(gameObject, destroyDropAfter);
    }
}
