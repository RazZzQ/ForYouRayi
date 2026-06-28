using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class World1MapRedesignSetup
{
    private const string ExpectedSceneName = "EscenaInicial_MapRedesign";

    [MenuItem("Tools/For You Rayi/World 1/Preparar estructura del rediseño")]
    public static void PrepareStructure()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != ExpectedSceneName)
        {
            EditorUtility.DisplayDialog(
                "Escena incorrecta",
                $"Abre {ExpectedSceneName} antes de preparar la estructura.",
                "Entendido"
            );
            return;
        }

        Undo.SetCurrentGroupName("Preparar estructura World 1");
        int undoGroup = Undo.GetCurrentGroup();

        Transform environment = GetOrCreateRoot(scene, "WorldEnvironment");
        Vector3 portalCenter = FindPortalGroundPosition();

        CreateZone(environment, "Zone_Awakening", portalCenter + new Vector3(0f, 0f, -12f));
        CreateZone(environment, "Zone_PortalClearing", portalCenter);
        CreateZone(environment, "Zone_FlowerGarden", portalCenter + new Vector3(15f, 0f, 8f));
        CreateZone(environment, "Zone_PinkGrove", portalCenter + new Vector3(-15f, 0f, 8f));
        CreateZone(environment, "Zone_Ruins", portalCenter + new Vector3(18f, 0f, 15f));
        CreateZone(environment, "Zone_Overlook", portalCenter + new Vector3(0f, 0f, 25f));
        GetOrCreateChild(environment, "Background");
        GetOrCreateChild(environment, "Navigation");

        Transform landingRoot = GetOrCreateChild(environment, "PieceLandingPoints");
        PortalPieceLandingLayout landingLayout =
            GetOrAddComponent<PortalPieceLandingLayout>(landingRoot.gameObject);

        Vector3[] landingOffsets =
        {
            new(11f, 0f, 5f),
            new(18f, 0f, 11f),
            new(-11f, 0f, 5f),
            new(-18f, 0f, 11f),
            new(-8f, 0f, 24f),
            new(8f, 0f, 24f)
        };

        for (int i = 0; i < landingOffsets.Length; i++)
        {
            Transform pointTransform = GetOrCreateChild(
                landingRoot,
                $"LandingPoint_{i + 1:00}"
            );
            pointTransform.position = SampleTerrain(portalCenter + landingOffsets[i]);

            PortalPieceLandingPoint point =
                GetOrAddComponent<PortalPieceLandingPoint>(pointTransform.gameObject);
            point.Configure($"portalpiece_{i + 1:00}", i);
            EditorUtility.SetDirty(point);
        }

        landingLayout.RefreshLandingPoints();
        EditorUtility.SetDirty(landingLayout);

        Transform restorationRoot = GetOrCreateChild(environment, "RestorationStages");
        WorldRestorationController restorationController =
            GetOrAddComponent<WorldRestorationController>(restorationRoot.gameObject);

        for (int i = 1; i <= 6; i++)
        {
            Transform stageTransform = GetOrCreateChild(
                restorationRoot,
                $"Stage_{i:00}"
            );
            Transform visuals = GetOrCreateChild(stageTransform, "Visuals");
            WorldRestorationStage stage =
                GetOrAddComponent<WorldRestorationStage>(stageTransform.gameObject);
            stage.Configure(i, false, visuals.gameObject);
            EditorUtility.SetDirty(stage);
        }

        Transform finalStageTransform = GetOrCreateChild(restorationRoot, "Stage_Final");
        Transform finalVisuals = GetOrCreateChild(finalStageTransform, "Visuals");
        WorldRestorationStage finalStage =
            GetOrAddComponent<WorldRestorationStage>(finalStageTransform.gameObject);
        finalStage.Configure(6, true, finalVisuals.gameObject);
        EditorUtility.SetDirty(finalStage);

        restorationController.RefreshStages();
        EditorUtility.SetDirty(restorationController);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = environment.gameObject;

        EditorUtility.DisplayDialog(
            "Estructura preparada",
            "Se crearon las zonas, los seis puntos de aterrizaje y las etapas de restauracion.",
            "Perfecto"
        );
    }

    private static void CreateZone(Transform parent, string name, Vector3 position)
    {
        Transform zone = GetOrCreateChild(parent, name);
        if (zone.childCount == 0)
            zone.position = SampleTerrain(position);
    }

    private static Transform GetOrCreateRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == name)
                return root.transform;

        GameObject created = new(name);
        Undo.RegisterCreatedObjectUndo(created, $"Crear {name}");
        SceneManager.MoveGameObjectToScene(created, scene);
        return created.transform;
    }

    private static Transform GetOrCreateChild(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
            return existing;

        GameObject created = new(name);
        Undo.RegisterCreatedObjectUndo(created, $"Crear {name}");
        created.transform.SetParent(parent, false);
        return created.transform;
    }

    private static T GetOrAddComponent<T>(GameObject target) where T : Component
    {
        T existing = target.GetComponent<T>();
        return existing != null ? existing : Undo.AddComponent<T>(target);
    }

    private static Vector3 FindPortalGroundPosition()
    {
        GameObject portalAnchor = GameObject.Find("PortalFromSky");
        Vector3 position = portalAnchor != null ? portalAnchor.transform.position : Vector3.zero;
        return SampleTerrain(position);
    }

    private static Vector3 SampleTerrain(Vector3 position)
    {
        Terrain terrain = Object.FindFirstObjectByType<Terrain>();
        if (terrain == null)
            return new Vector3(position.x, 0f, position.z);

        position.y = terrain.SampleHeight(position) + terrain.transform.position.y + 0.08f;
        return position;
    }
}
