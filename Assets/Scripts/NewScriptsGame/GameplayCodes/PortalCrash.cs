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

    [Header("Spawn placement")]
    public bool snapToGroundOnSpawn = true;
    public LayerMask groundMask = ~0;            // todo por defecto
    public float snapRayUp = 5f;                 // desde arriba para asegurar hit
    public float snapRayDown = 200f;             // distancia hacia abajo
    public float groundYOffset = 0.02f;          // levanta un pelín

    [Header("MeshCollider Convex")]
    public bool setMeshCollidersConvexWhileFalling = true;
    public bool setMeshCollidersConcaveAfterImpact = true;

    [Header("Post impact - root physics")]
    public bool stopRootPhysicsAfterImpact = true;

    [Header("Scatter distance control")]
    public float minOutwardForce = 6f;
    public float extraOutwardForce = 12f;

    [Header("Piece settle (optimization)")]
    public float settleAfterSeconds = 2.5f;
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
    public Vector3 ScaleCopies = Vector3.one;
    public float dispersionCenter;

    [Header("Lock shader")]
    public string dissolveProperty = "_DissolveAmount";
    [Range(0f, 1f)] public float lockedDissolveValue = 1f;

    [Header("Physics for spawned pieces")]
    public float pieceMass = 1f;
    public float pieceLinearDamping = 0.2f;
    public float pieceAngularDamping = 0.05f;
    public CollisionDetectionMode pieceCollision = CollisionDetectionMode.ContinuousDynamic;

    [Header("Convex Switch Delay")]
    public float convexDisableDelay = 0.2f;

    private bool impacted;

    private void Awake()
    {
        impacted = false;

        // ✅ Forzar estado inicial SIEMPRE (evita clones apagados)
        ForceInitialActiveState();

        // ✅ Snap al suelo al instanciar (si tu prefab está en Y=40, baja)
        if (snapToGroundOnSpawn)
            SnapRootToGround();
    }

    private void Reset()
    {
        rootColliderToTrigger = GetComponent<Collider>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (impacted) return;

        // ✅ Solo reaccionar si golpea el suelo
        if (!collision.collider.CompareTag("Ground"))
            return;

        var rb = GetComponent<Rigidbody>();
        float speed = rb != null ? rb.linearVelocity.magnitude : collision.relativeVelocity.magnitude;

        if (speed < minImpactSpeed)
            return;

        impacted = true;

        // ✅ parar física del root
        if (stopRootPhysicsAfterImpact)
        {
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;

                // 🔥 CAMBIO CLAVE
                rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

                rb.useGravity = false;
                rb.isKinematic = true;
                // 🔥 esperar antes de desactivar convex
                if (setMeshCollidersConcaveAfterImpact)
                    StartCoroutine(DisableConvexAfterRootSettled(rb));
            }
        }

        // ✅ root collider pasa a trigger (como pediste)
        if (setRootColliderTriggerOnImpact && rootColliderToTrigger != null)
            rootColliderToTrigger.isTrigger = true;

        // ✅ Ahora que ya no es dinámico, podemos poner concave (convex OFF)
        if (setMeshCollidersConcaveAfterImpact)
            SetAllChildMeshCollidersConvex(false);

        Vector3 impactPoint = collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position;

        // Ocultar cuerpo del portal (opción C)
        HidePortalBodyButKeepFixed();

        // Clonar y dispersar piezas
        SpawnAndScatterPieces(impactPoint);
    }

    private void ForceInitialActiveState()
    {
        // Portal visible al spawnear
        SetPortalVisible(true);

        // Asegurar portalFixed prendido al inicio (IMPORTANTE)
        if (portalFixed != null)
            portalFixed.gameObject.SetActive(true);
            

        // extraBody visibles
        foreach (var go in extraBodyToHide)
            if (go != null) go.SetActive(true);
    }

    private void SnapRootToGround()
    {
        Vector3 origin = transform.position + Vector3.up * snapRayUp;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, snapRayUp + snapRayDown, groundMask, QueryTriggerInteraction.Ignore))
        {
            Vector3 p = transform.position;
            p.y = hit.point.y + groundYOffset;
            transform.position = p;
        }
    }

    private void SetAllChildMeshCollidersConvex(bool convex)
    {
        // OJO: mesh colliders concave + rigidbody dinámico = warning.
        // Aquí lo usamos: convex ON mientras cae; convex OFF luego del impacto (cuando rb es kinematic).
        var mcs = GetComponentsInChildren<MeshCollider>(true);
        foreach (var mc in mcs)
        {
            if (mc == null) continue;
            mc.convex = convex;
        }
    }

    private void HidePortalBodyButKeepFixed()
    {
        /*HashSet<Transform> keep = new();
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
            if (go != null) go.SetActive(false);*/

        // ✅ En el momento del impacto, sí lo escondemos para que luego lo “armes”
        if (portalFixed != null)
            portalFixed.gameObject.SetActive(false);
    }

    private void SpawnAndScatterPieces(Vector3 explosionOrigin)
    {
        var pieceParents = FindScatterPieceParents();
        int count = pieceParents.Count;
        if (count == 0) return;

        float goldenAngle = 137.50776405f;

        for (int i = 0; i < count; i++)
        {
            var piece = pieceParents[i];

            GameObject clone = Instantiate(piece.gameObject, piece.position, piece.rotation);
            var idSrc = piece.GetComponent<PortalPieceId>();
            string itemId = idSrc != null ? idSrc.itemId : "portal_piece_unknown";

            clone.name = piece.name + "_RUNTIME";
            clone.transform.SetParent(null, true);

            // escala limpia
            clone.transform.localScale = ScaleCopies;

            // Lock shader + collider de bloqueo
            var runtime = clone.GetComponent<PortalScatterPieceRuntime>();
            if (runtime == null) runtime = clone.AddComponent<PortalScatterPieceRuntime>();
            runtime.lockChildName = lockChildName;
            runtime.dissolveProperty = dissolveProperty;
            runtime.PrepareRuntimePiece(clone, itemId);
            runtime.SetLocked(lockedDissolveValue);

            if (addBoxColliderToLockCube)
                runtime.EnsureLockCubeCollider();

            // Rigidbody
            var rb = clone.GetComponent<Rigidbody>();
            if (rb == null) rb = clone.AddComponent<Rigidbody>();

            rb.mass = pieceMass;
            rb.linearDamping = pieceLinearDamping;
            rb.angularDamping = pieceAngularDamping;
            rb.collisionDetectionMode = pieceCollision;

            // direcciones separadas
            float angleDeg = (i * goldenAngle) % 360f;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 outwardDir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad)).normalized;

            rb.AddForce(outwardDir * minOutwardForce, ForceMode.Impulse);

            Vector3 randomExplosionPoint = explosionOrigin + Random.insideUnitSphere * 0.8f;
            float force = Random.Range(scatterForce * 0.85f, scatterForce * 1.25f);

            rb.AddExplosionForce(force, randomExplosionPoint, scatterRadius, force * scatterUpModifier, ForceMode.Impulse);
            rb.AddForce(outwardDir * Random.Range(extraOutwardForce * 0.8f, extraOutwardForce * 1.2f), ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * scatterTorque, ForceMode.Impulse);

            if (makePiecesKinematicAfterSettle && settleAfterSeconds > 0f)
                StartCoroutine(SettlePieceAfterDelay(rb, settleAfterSeconds));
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
    private IEnumerator DisableConvexAfterRootSettled(Rigidbody rb)
    {
        // esperar un poco para que Unity procese el cambio de modo
        yield return new WaitForSeconds(convexDisableDelay);

        // asegurarse que el rigidbody ya esté estable
        if (rb != null)
        {
            if (!rb.isKinematic)
                rb.isKinematic = true;

            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
        }

        // ahora sí: mesh colliders concave
        SetAllChildMeshCollidersConvex(false);
    }
}
