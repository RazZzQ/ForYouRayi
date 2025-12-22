using UnityEngine;
using System.Collections.Generic;
using System.Collections;
public class PortalCrash : MonoBehaviour
{
    [Header("Detect scatter pieces")]
    public string lockChildName = "BloqAndUnbloqCubeShader";

    [Header("Keep for later animation")]
    public Transform portalFixed;                 // tu PortalFixed
    public List<GameObject> extraBodyToHide = new();

    [Header("Root collider behavior")]
    public Collider rootColliderToTrigger;        // BoxCollider del PivotPortal
    public bool setRootColliderTriggerOnImpact = true;

    [Header("Post impact - root physics")]
    public bool stopRootPhysicsAfterImpact = true;

    [Header("Scatter distance control")]
    public float minOutwardForce = 6f;          // fuerza mínima hacia afuera
    public float extraOutwardForce = 12f;       // empuje extra hacia afuera
    public float minHorizontalOutward = 0.6f;   // evita direcciones casi al centro

    [Header("Piece settle (optimization)")]
    public float settleAfterSeconds = 2.5f;     // tiempo hasta volverlas estáticas
    public bool makePiecesKinematicAfterSettle = true;
    public bool freezePieceRotationAfterSettle = false;

    [Header("Lock Cube Collider")]
    public bool addBoxColliderToLockCube = true;

    [Header("Impact")]
    public float minImpactSpeed = 2.0f;
    public float scatterForce = 12f;
    public float scatterRadius = 5f;
    public float scatterUpModifier = 0.8f;
    public float scatterTorque = 10f;
    public Vector3 ScaleCopies;
    public float dispersionCenter;
    
    [Header("Lock shader")]
    public string dissolveProperty = "_DissolveAmount";
    [Range(0f, 1f)] public float lockedDissolveValue = 1f;

    [Header("Physics for spawned pieces")]
    public float pieceMass = 1f;
    public float pieceLinearDamping = 0.2f;
    public float pieceAngularDamping = 0.05f;
    public CollisionDetectionMode pieceCollision =
        CollisionDetectionMode.ContinuousDynamic;

    public bool impacted;

    private void Awake()
    {
        impacted = false;

        // Asegurar estado inicial visible
        SetPortalVisible(true);
    }

    private void Reset()
    {
        rootColliderToTrigger = GetComponent<Collider>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        Debug.Log("[PortalCrash] Collision with: " + collision.collider.name);

        if(rootColliderToTrigger.CompareTag("Ground"))  impacted = true;
        if (impacted) return;
        
        var rb = GetComponent<Rigidbody>();
        float speed = rb != null
            ? rb.linearVelocity.magnitude
            : collision.relativeVelocity.magnitude;
        Debug.Log($"[PortalCrash] speed={speed} (minImpactSpeed={minImpactSpeed})");

        if (speed < minImpactSpeed) {
        Debug.Log("[PortalCrash] EXIT: speed below threshold");
        return;
    }

        impacted = true;
        if (stopRootPhysicsAfterImpact)
        {
            var rbRoot = GetComponent<Rigidbody>();
            if (rbRoot != null)
            {
                rbRoot.linearVelocity = Vector3.zero;
                rbRoot.angularVelocity = Vector3.zero;
                rbRoot.useGravity = false;
                rbRoot.isKinematic = true;
            }
        }
        Debug.Log("[PortalCrash] impacted=true, running impact logic now");

        Vector3 impactPoint =
            collision.contacts.Length > 0
            ? collision.contacts[0].point
            : transform.position;
        Debug.Log($"[PortalCrash] impactPoint={impactPoint}");

        // Root collider pasa a trigger
        if (setRootColliderTriggerOnImpact && rootColliderToTrigger != null)
        {
            rootColliderToTrigger.isTrigger = true;
            Debug.Log("[PortalCrash] root collider set to Trigger");
        }
        else
        {
            Debug.Log("[PortalCrash] root collider NOT set (ref missing or flag off)");
        }

        Debug.Log("[PortalCrash] calling HidePortalBodyButKeepFixed()");

        // Ocultar cuerpo del portal (opción C)
        HidePortalBodyButKeepFixed();
        Debug.Log("[PortalCrash] calling SpawnAndScatterPieces()");

        // Clonar y dispersar piezas
        SpawnAndScatterPieces(impactPoint);
        Debug.Log("[PortalCrash] impact logic DONE");

    }

    private void HidePortalBodyButKeepFixed()
    {
        HashSet<Transform> keep = new();
        if (portalFixed != null)
        {
            keep.Add(portalFixed);
            foreach (Transform t in portalFixed.GetComponentsInChildren<Transform>(true))
                keep.Add(t);
        }

        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (keep.Contains(r.transform)) continue;
            r.enabled = false;
        }

        foreach (var c in GetComponentsInChildren<Collider>(true))
        {
            if (keep.Contains(c.transform)) continue;
            if (c == rootColliderToTrigger) continue;
            c.enabled = false;
        }

        foreach (var go in extraBodyToHide)
            if (go != null) go.SetActive(false);

        if (portalFixed != null)
            portalFixed.gameObject.SetActive(false);
    }

    private void SpawnAndScatterPieces(Vector3 explosionOrigin)
    {
        var pieceParents = FindScatterPieceParents();
        int count = pieceParents.Count;
        if (count == 0) return;

        // Generar direcciones bien separadas (círculo) para que no salgan juntas
        float goldenAngle = 137.50776405f; // separación bonita
        Vector3 origin = explosionOrigin;

        for (int i = 0; i < count; i++)
        {
            var piece = pieceParents[i];

            GameObject clone = Instantiate(piece.gameObject, piece.position, piece.rotation);
            var idSrc = piece.GetComponent<PortalPieceId>();
            string itemId = idSrc != null ? idSrc.itemId : "portal_piece_unknown";
            clone.name = piece.name + "_RUNTIME";
            clone.transform.SetParent(null, true);

            // 🔥 escala limpia
            clone.transform.localScale = ScaleCopies;

            // Lock shader + collider de bloqueo
            var runtime = clone.GetComponent<PortalScatterPieceRuntime>();
            if (runtime == null) runtime = clone.AddComponent<PortalScatterPieceRuntime>();
            runtime.PrepareRuntimePiece(clone, itemId);
            runtime.lockChildName = lockChildName;
            runtime.dissolveProperty = dissolveProperty;
            runtime.SetLocked(lockedDissolveValue);

            if (addBoxColliderToLockCube)
            {
                runtime.EnsureLockCubeCollider();
            }

            // Rigidbody
            var rb = clone.GetComponent<Rigidbody>();
            if (rb == null) rb = clone.AddComponent<Rigidbody>();

            rb.mass = pieceMass;
            rb.linearDamping = pieceLinearDamping;
            rb.angularDamping = pieceAngularDamping;
            rb.collisionDetectionMode = pieceCollision;

            // 1) dirección separada (anillo)
            float angleDeg = (i * goldenAngle) % 360f;
            float angleRad = angleDeg * Mathf.Deg2Rad;

            Vector3 outwardDir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad)).normalized;

            // 2) fuerza mínima hacia afuera (garantiza que salgan del centro)
            rb.AddForce(outwardDir * minOutwardForce, ForceMode.Impulse);

            // 3) explosión con punto random pequeño para variación (sin agrupar)
            Vector3 randomExplosionPoint = origin + Random.insideUnitSphere * 0.8f;
            float force = Random.Range(scatterForce * 0.85f, scatterForce * 1.25f);

            rb.AddExplosionForce(force, randomExplosionPoint, scatterRadius, force * scatterUpModifier, ForceMode.Impulse);

            // 4) empuje extra hacia afuera para que terminen lejos
            rb.AddForce(outwardDir * Random.Range(extraOutwardForce * 0.8f, extraOutwardForce * 1.2f), ForceMode.Impulse);

            // torque
            rb.AddTorque(Random.insideUnitSphere * scatterTorque, ForceMode.Impulse);

            // Optimización: volver estática luego
            if (makePiecesKinematicAfterSettle && settleAfterSeconds > 0f)
            {
                StartCoroutine(SettlePieceAfterDelay(rb, settleAfterSeconds));
            }
        }
}
    private List<Transform> FindScatterPieceParents()
    {
        var list = new List<Transform>();

        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t == transform) continue;
            if (HasDirectChildNamed(t, lockChildName))
                list.Add(t);
        }

        return list;
    }

    private bool HasDirectChildNamed(Transform parent, string childName)
    {
        foreach (Transform ch in parent)
            if (ch.name == childName) return true;
        return false;
    }
    private void SetPortalVisible(bool visible)
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true))
            r.enabled = visible;

        foreach (var c in GetComponentsInChildren<Collider>(true))
            c.enabled = visible;
    }
    private IEnumerator SettlePieceAfterDelay(Rigidbody rb, float seconds)
    {
        yield return new WaitForSeconds(seconds);

        if (rb == null) yield break;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        if (freezePieceRotationAfterSettle)
            rb.constraints = RigidbodyConstraints.FreezeRotation;

        rb.isKinematic = true;
    }
}
