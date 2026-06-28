using UnityEngine;

public class StartIntroOnTrigger : MonoBehaviour
{
    public IntroController intro;
    [SerializeField] private CinematicDirector cinematicDirector;
    [SerializeField] private string cinematicId = "portal_first_contact";
    [SerializeField] private bool useCinematicIfAvailable = true;
    [SerializeField] private World1FlowController world1Flow;
    [SerializeField] private GameObject[] objectsToDisableOnTrigger;
    [SerializeField] private bool findSceneInstanceIfNeeded = true;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (intro == null) return;

        if (world1Flow == null)
            world1Flow = FindFirstObjectByType<World1FlowController>();
        if (world1Flow != null && !world1Flow.CanStartPortalArrival)
            return;

        DisableObjects();

        if (useCinematicIfAvailable)
        {
            if (cinematicDirector == null)
                cinematicDirector = FindFirstObjectByType<CinematicDirector>();

            if (cinematicDirector != null && cinematicDirector.TryPlay(cinematicId, intro.gameObject))
            {
                world1Flow?.NotifyPortalArrivalStarted();
                gameObject.SetActive(false);
                return;
            }
        }

        intro.StartIntro();
        world1Flow?.NotifyPortalArrivalStarted();
        gameObject.SetActive(false);
    }

    private void DisableObjects()
    {
        if (objectsToDisableOnTrigger == null) return;

        foreach (var target in objectsToDisableOnTrigger)
        {
            var resolved = ResolveSceneObject(target);
            if (resolved != null)
                resolved.SetActive(false);
        }
    }

    private GameObject ResolveSceneObject(GameObject target)
    {
        if (target == null) return null;
        if (!findSceneInstanceIfNeeded) return target;
        if (target.scene.IsValid() && target.scene.isLoaded) return target;

        foreach (var transformInScene in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (transformInScene == null) continue;
            if (transformInScene.name != target.name) continue;
            if (!transformInScene.gameObject.scene.IsValid()) continue;
            if (!transformInScene.gameObject.scene.isLoaded) continue;

            return transformInScene.gameObject;
        }

        return target;
    }
}
