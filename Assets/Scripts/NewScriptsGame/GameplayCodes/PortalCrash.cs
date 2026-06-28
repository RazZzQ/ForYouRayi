using UnityEngine;
using System.Collections.Generic;
using System.Collections;
public class PortalCrash : MonoBehaviour
{
    [Header("Data")]
    public ItemDatabase itemDatabase;

    [Header("Detect scatter pieces")]
    public string lockChildName = "BloqAndUnbloqCubeShader";

    [Header("Keep for later animation")]
    public Transform portalFixed;                 // tu PortalFixed
    public List<GameObject> extraBodyToHide = new();
    public bool hidePortalFixedOnImpact;

    [Header("Root collider behavior")]
    public Collider rootColliderToTrigger;        // BoxCollider del PivotPortal
    public bool setRootColliderTriggerOnImpact = true;
    public bool keepRootColliderTriggerWhenRebuilt = true;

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

    [Header("Piece Collision Safety")]
    public bool ignorePortalCollisionOnLaunch = true;
    public float collisionRestoreDelay = 1.15f;
    public float safeRestoreDistance = 3.5f;
    public bool useDistanceBasedCollisionRestore = true;
    public float collisionRestoreMaxWait = 3f;
    public float launchSpawnPadding = 0.28f;
    public float minimumOutwardLaunchDistance = 0.85f;

    [Header("Piece Launch Control")]
    public float pieceLaunchStagger = 0.06f;
    public float radialDirectionRandomAngle = 10f;
    public float launchVerticalModifier = 0.55f;
    public float launchForceRandomness = 0.18f;
    public float maxLaunchVelocity = 15f;
    public float launchTorqueRandomness = 0.35f;

    [Header("Directed Landing (Optional)")]
    [SerializeField] private bool useSceneLandingLayout = true;
    [SerializeField] private PortalPieceLandingLayout sceneLandingLayout;

    [Header("Convex Switch Delay")]
    public float convexDisableDelay = 0.2f;

    private bool impacted;
    private readonly List<GameObject> spawnedRuntimePieces = new();
    private readonly List<GameObject> hiddenSourcePieces = new();

    public void PrepareForRebuiltPortal()
    {
        impacted = true;

        var rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        if (rootColliderToTrigger != null)
        {
            rootColliderToTrigger.enabled = true;
            rootColliderToTrigger.isTrigger = keepRootColliderTriggerWhenRebuilt;
        }

        CleanupRuntimePieces();
        RestoreSourcePiecesForRebuild();

        if (setMeshCollidersConcaveAfterImpact)
            SetAllChildMeshCollidersConvex(false);

        SetPortalVisible(true);

        if (portalFixed != null)
            portalFixed.gameObject.SetActive(true);
    }

    private void Awake()
    {
        impacted = false;
        ResolveItemDatabase();

        if (setMeshCollidersConvexWhileFalling)
            SetAllChildMeshCollidersConvex(true);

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

    private void ResolveItemDatabase()
    {
        if (itemDatabase != null) return;
        if (GameDatabaseProvider.I == null) return;

        itemDatabase = GameDatabaseProvider.I.itemDatabase;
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

        if (hidePortalFixedOnImpact && portalFixed != null)
            portalFixed.gameObject.SetActive(false);
    }

    private void SpawnAndScatterPieces(Vector3 explosionOrigin)
    {
        var pieceParents = FindScatterPieceParents();
        int count = pieceParents.Count;
        if (count == 0) return;

        float goldenAngle = 137.50776405f;
        var portalColliders = CachePortalColliders();
        PortalPieceLandingLayout activeLandingLayout = ResolveLandingLayout();

        for (int i = 0; i < count; i++)
        {
            var piece = pieceParents[i];

            GameObject clone = Instantiate(piece.gameObject, piece.position, piece.rotation);
            spawnedRuntimePieces.Add(clone);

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
            runtime.PrepareRuntimePiece(clone, itemId, itemDatabase);
            runtime.SetLocked(lockedDissolveValue);

            var pieceRuntime = clone.GetComponent<PortalPieceRuntime>();
            if (pieceRuntime != null && idSrc != null)
            {
                pieceRuntime.ConfigureUnlockSequence(
                    idSrc.unlockSequence,
                    idSrc.delayBetweenSteps,
                    idSrc.keepCompletedStepsAfterFailure
                );
            }

            if (addBoxColliderToLockCube)
                runtime.EnsureLockCubeCollider();

            // Rigidbody
            var rb = clone.GetComponent<Rigidbody>();
            if (rb == null) rb = clone.AddComponent<Rigidbody>();

            rb.isKinematic = true;
            rb.useGravity = true;
            rb.mass = pieceMass;
            rb.linearDamping = pieceLinearDamping;
            rb.angularDamping = pieceAngularDamping;
            rb.collisionDetectionMode = pieceCollision;

            // direcciones separadas
            float angleDeg = (i * goldenAngle) % 360f;
            angleDeg += Random.Range(-radialDirectionRandomAngle, radialDirectionRandomAngle);
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 outwardDir = new Vector3(Mathf.Cos(angleRad), launchVerticalModifier, Mathf.Sin(angleRad)).normalized;
            var pieceColliders = GetPieceColliders(clone);

            clone.transform.position = GetSafePieceLaunchPosition(clone.transform.position, outwardDir, pieceColliders, portalColliders);
            ResolveInitialPenetration(clone.transform, pieceColliders, portalColliders);

            if (ignorePortalCollisionOnLaunch)
            {
                var temporaryIgnore = clone.GetComponent<PortalTemporaryCollisionIgnore>();
                if (temporaryIgnore == null)
                    temporaryIgnore = clone.AddComponent<PortalTemporaryCollisionIgnore>();

                temporaryIgnore.Begin(
                    pieceColliders,
                    portalColliders,
                    transform,
                    collisionRestoreDelay,
                    useDistanceBasedCollisionRestore,
                    safeRestoreDistance,
                    collisionRestoreMaxWait
                );
            }

            float launchDelay = i * Mathf.Max(0f, pieceLaunchStagger);
            StartCoroutine(LaunchPieceSafely(rb, outwardDir, explosionOrigin, launchDelay));

            PortalPieceLandingPoint landingPoint = null;
            bool hasDirectedLanding = activeLandingLayout != null &&
                                      activeLandingLayout.TryGetLandingPoint(
                                          itemId,
                                          i,
                                          out landingPoint
                                      );

            if (hasDirectedLanding)
            {
                float guideDelay = Mathf.Max(
                    launchDelay + 0.1f,
                    activeLandingLayout.GuideStartDelay +
                    i * activeLandingLayout.PieceStagger
                );
                StartCoroutine(GuidePieceToLandingPoint(
                    rb,
                    landingPoint,
                    guideDelay,
                    activeLandingLayout.TravelDuration,
                    activeLandingLayout.ArcHeight
                ));
            }
            else if (makePiecesKinematicAfterSettle && settleAfterSeconds > 0f)
                StartCoroutine(SettlePieceAfterDelay(rb, settleAfterSeconds + i * Mathf.Max(0f, pieceLaunchStagger)));

            StopPieceVisualEffects(piece.gameObject);
            HideSourcePiece(piece.gameObject);
        }
    }

    private PortalPieceLandingLayout ResolveLandingLayout()
    {
        if (!useSceneLandingLayout)
            return null;

        if (sceneLandingLayout == null)
            sceneLandingLayout = FindFirstObjectByType<PortalPieceLandingLayout>();

        return sceneLandingLayout != null && sceneLandingLayout.DirectedLandingEnabled
            ? sceneLandingLayout
            : null;
    }

    private List<Collider> CachePortalColliders()
    {
        var colliders = new List<Collider>();
        foreach (var collider in GetComponentsInChildren<Collider>(true))
        {
            if (collider == null) continue;
            if (!collider.enabled) continue;
            colliders.Add(collider);
        }

        return colliders;
    }

    private List<Collider> GetPieceColliders(GameObject piece)
    {
        var colliders = new List<Collider>();
        if (piece == null) return colliders;

        foreach (var collider in piece.GetComponentsInChildren<Collider>(true))
        {
            if (collider == null) continue;
            if (!collider.enabled) continue;
            colliders.Add(collider);
        }

        return colliders;
    }

    private Vector3 GetSafePieceLaunchPosition(Vector3 startPosition, Vector3 outwardDir, List<Collider> pieceColliders, List<Collider> portalColliders)
    {
        float pieceExtent = EstimatePieceExtent(pieceColliders);
        float outwardDistance = Mathf.Max(minimumOutwardLaunchDistance, pieceExtent + launchSpawnPadding);
        return startPosition + outwardDir.normalized * outwardDistance;
    }

    private float EstimatePieceExtent(List<Collider> pieceColliders)
    {
        if (pieceColliders == null || pieceColliders.Count == 0)
            return launchSpawnPadding;

        Bounds bounds = pieceColliders[0].bounds;
        bool hasBounds = false;

        for (int i = 0; i < pieceColliders.Count; i++)
        {
            var collider = pieceColliders[i];
            if (collider == null || !collider.enabled) continue;

            if (!hasBounds)
            {
                bounds = collider.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(collider.bounds);
            }
        }

        return hasBounds ? bounds.extents.magnitude * 0.35f : launchSpawnPadding;
    }

    private void ResolveInitialPenetration(Transform pieceTransform, List<Collider> pieceColliders, List<Collider> portalColliders)
    {
        if (pieceTransform == null || pieceColliders == null || portalColliders == null)
            return;

        for (int pass = 0; pass < 3; pass++)
        {
            bool corrected = false;

            for (int i = 0; i < pieceColliders.Count; i++)
            {
                Collider pieceCollider = pieceColliders[i];
                if (pieceCollider == null || !pieceCollider.enabled) continue;

                for (int j = 0; j < portalColliders.Count; j++)
                {
                    Collider portalCollider = portalColliders[j];
                    if (portalCollider == null || !portalCollider.enabled) continue;
                    if (pieceCollider == portalCollider) continue;

                    if (Physics.ComputePenetration(
                            pieceCollider,
                            pieceCollider.transform.position,
                            pieceCollider.transform.rotation,
                            portalCollider,
                            portalCollider.transform.position,
                            portalCollider.transform.rotation,
                            out Vector3 direction,
                            out float distance))
                    {
                        pieceTransform.position += direction * (distance + launchSpawnPadding * 0.25f);
                        corrected = true;
                    }
                }
            }

            if (!corrected)
                break;
        }
    }

    private IEnumerator LaunchPieceSafely(Rigidbody rb, Vector3 outwardDir, Vector3 explosionOrigin, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        if (rb == null)
            yield break;

        rb.isKinematic = false;
        rb.WakeUp();

        float randomScale = Random.Range(1f - launchForceRandomness, 1f + launchForceRandomness);
        float outwardForce = (minOutwardForce + extraOutwardForce) * randomScale;
        Vector3 launchDirection = outwardDir.normalized;

        rb.AddForce(launchDirection * outwardForce, ForceMode.Impulse);

        Vector3 randomExplosionPoint = explosionOrigin + Random.insideUnitSphere * 0.65f;
        float force = Random.Range(scatterForce * (1f - launchForceRandomness), scatterForce * (1f + launchForceRandomness));
        rb.AddExplosionForce(force, randomExplosionPoint, scatterRadius, force * scatterUpModifier, ForceMode.Impulse);

        float torqueScale = Random.Range(1f - launchTorqueRandomness, 1f + launchTorqueRandomness);
        rb.AddTorque(Random.insideUnitSphere * scatterTorque * torqueScale, ForceMode.Impulse);

        if (maxLaunchVelocity > 0f && rb.linearVelocity.magnitude > maxLaunchVelocity)
            rb.linearVelocity = rb.linearVelocity.normalized * maxLaunchVelocity;
    }

    private IEnumerator GuidePieceToLandingPoint(
        Rigidbody rb,
        PortalPieceLandingPoint landingPoint,
        float delay,
        float duration,
        float arcHeight)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        if (rb == null || landingPoint == null)
            yield break;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
        rb.isKinematic = true;
        rb.detectCollisions = false;

        Transform pieceTransform = rb.transform;
        Vector3 startPosition = pieceTransform.position;
        Quaternion startRotation = pieceTransform.rotation;
        Vector3 endPosition = landingPoint.LandingPosition;
        Quaternion endRotation = landingPoint.LandingRotation;
        float safeDuration = Mathf.Max(0.1f, duration);
        float elapsed = 0f;

        while (elapsed < safeDuration && rb != null && landingPoint != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            float smoothT = t * t * (3f - 2f * t);
            Vector3 arcOffset = Vector3.up * Mathf.Sin(smoothT * Mathf.PI) * arcHeight;

            pieceTransform.SetPositionAndRotation(
                Vector3.Lerp(startPosition, endPosition, smoothT) + arcOffset,
                Quaternion.Slerp(startRotation, endRotation, smoothT)
            );
            yield return null;
        }

        if (rb == null || landingPoint == null)
            yield break;

        pieceTransform.SetPositionAndRotation(endPosition, endRotation);
        rb.detectCollisions = true;
        rb.useGravity = false;
        rb.isKinematic = true;
        Physics.SyncTransforms();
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

    private void CleanupRuntimePieces()
    {
        for (int i = spawnedRuntimePieces.Count - 1; i >= 0; i--)
        {
            var piece = spawnedRuntimePieces[i];
            spawnedRuntimePieces.RemoveAt(i);

            if (piece == null) continue;

            StopPieceVisualEffects(piece);

            Destroy(piece);
        }

        var leftovers = FindObjectsByType<PortalPieceRuntime>(FindObjectsSortMode.None);
        foreach (var runtimePiece in leftovers)
        {
            if (runtimePiece == null) continue;

            var go = runtimePiece.gameObject;
            if (go == null || !go.name.EndsWith("_RUNTIME")) continue;

            StopPieceVisualEffects(go);

            Destroy(go);
        }
    }

    private void HideSourcePiece(GameObject piece)
    {
        if (piece == null) return;

        if (!hiddenSourcePieces.Contains(piece))
            hiddenSourcePieces.Add(piece);

        piece.SetActive(false);
    }

    private void RestoreSourcePiecesForRebuild()
    {
        foreach (var piece in hiddenSourcePieces)
        {
            if (piece == null) continue;

            piece.SetActive(true);
            StopPieceVisualEffects(piece);
        }
    }

    private void StopPieceVisualEffects(GameObject piece)
    {
        if (piece == null) return;

        var locators = piece.GetComponentsInChildren<PieceLocator>(true);
        foreach (var locator in locators)
            if (locator != null) locator.Deactivate();

        var particleSystems = piece.GetComponentsInChildren<ParticleSystem>(true);
        foreach (var ps in particleSystems)
        {
            if (ps == null) continue;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.gameObject.SetActive(false);
        }

        var lights = piece.GetComponentsInChildren<Light>(true);
        foreach (var lightSource in lights)
            if (lightSource != null) lightSource.enabled = false;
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
