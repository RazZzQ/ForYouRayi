using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PortalTemporaryCollisionIgnore : MonoBehaviour
{
    private readonly List<CollisionPair> pairs = new();
    private Coroutine restoreRoutine;

    public void Begin(
        IReadOnlyList<Collider> pieceColliders,
        IReadOnlyList<Collider> portalColliders,
        Transform portalRoot,
        float restoreDelay,
        bool useDistanceBasedRestore,
        float safeRestoreDistance,
        float maxWait)
    {
        RestoreNow();

        if (pieceColliders == null || portalColliders == null)
            return;

        for (int i = 0; i < pieceColliders.Count; i++)
        {
            Collider pieceCollider = pieceColliders[i];
            if (!IsUsable(pieceCollider)) continue;

            for (int j = 0; j < portalColliders.Count; j++)
            {
                Collider portalCollider = portalColliders[j];
                if (!IsUsable(portalCollider)) continue;
                if (pieceCollider == portalCollider) continue;

                Physics.IgnoreCollision(pieceCollider, portalCollider, true);
                pairs.Add(new CollisionPair(pieceCollider, portalCollider));
            }
        }

        if (pairs.Count == 0)
            return;

        restoreRoutine = StartCoroutine(RestoreAfterDelay(portalRoot, restoreDelay, useDistanceBasedRestore, safeRestoreDistance, maxWait));
    }

    public void RestoreNow()
    {
        if (restoreRoutine != null)
        {
            StopCoroutine(restoreRoutine);
            restoreRoutine = null;
        }

        for (int i = pairs.Count - 1; i >= 0; i--)
        {
            var pair = pairs[i];
            if (pair.A != null && pair.B != null)
                Physics.IgnoreCollision(pair.A, pair.B, false);
        }

        pairs.Clear();
    }

    private IEnumerator RestoreAfterDelay(Transform portalRoot, float restoreDelay, bool useDistanceBasedRestore, float safeRestoreDistance, float maxWait)
    {
        if (restoreDelay > 0f)
            yield return new WaitForSeconds(restoreDelay);

        if (useDistanceBasedRestore && portalRoot != null && safeRestoreDistance > 0f)
        {
            float elapsed = 0f;
            float waitLimit = Mathf.Max(restoreDelay, maxWait);
            while (elapsed < waitLimit)
            {
                if (Vector3.Distance(transform.position, portalRoot.position) >= safeRestoreDistance)
                    break;

                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        RestoreNow();
    }

    private void OnDisable()
    {
        RestoreNow();
    }

    private void OnDestroy()
    {
        RestoreNow();
    }

    private static bool IsUsable(Collider collider)
    {
        return collider != null && collider.enabled && collider.gameObject.activeInHierarchy;
    }

    private readonly struct CollisionPair
    {
        public readonly Collider A;
        public readonly Collider B;

        public CollisionPair(Collider a, Collider b)
        {
            A = a;
            B = b;
        }
    }
}
