using UnityEngine;
using UnityEditor;

public class TreePainterTool : EditorWindow
{
    [Header("Prefabs")]
    public GameObject[] prefabs;

    [Header("Brush")]
    public float brushRadius = 5f;
    public int countPerStroke = 5;
    public float yOffset = 0f;

    [Header("Continuous Painting Optimization")]
    public float minStrokeDistance = 1.0f;  // distancia mínima entre strokes al arrastrar
    public float minStrokeTime = 0.06f;     // tiempo mínimo entre strokes al arrastrar

    [Header("Random")]
    public Vector2 randomScale = new Vector2(0.9f, 1.2f);
    public bool randomYaw = true;

    [Header("Placement Filters")]
    public bool alignToNormal = false;
    public float maxSlope = 45f; // degrees
    public LayerMask paintMask = ~0;
    public bool includeTriggers = false;

    [Header("Raycast Robustness")]
    public bool hitBackfaces = true; // clave para planes/meshcolliders
    public float raycastMaxDistance = 10000f;

    [Header("Parenting")]
    public Transform parentForInstances;

    [Header("Debug")]
    public bool showHitInfo = false;

    private bool painting;
    private Vector3 hitPos;
    private Vector3 hitNormal;
    private bool hasHit;

    private Vector3 lastStrokePos;
    private double lastStrokeTime;

    [MenuItem("Tools/Tree Painter")]
    public static void Open()
    {
        GetWindow<TreePainterTool>("Tree Painter");
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += DuringSceneGUI;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= DuringSceneGUI;
    }

    private void OnGUI()
    {
        SerializedObject so = new SerializedObject(this);

        EditorGUILayout.LabelField("Prefabs", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(so.FindProperty("prefabs"), true);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Brush", EditorStyles.boldLabel);
        brushRadius = EditorGUILayout.Slider("Radius", brushRadius, 0.2f, 50f);
        countPerStroke = EditorGUILayout.IntSlider("Count per stroke", countPerStroke, 1, 200);
        yOffset = EditorGUILayout.FloatField("Y Offset", yOffset);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Continuous Painting Optimization", EditorStyles.boldLabel);
        minStrokeDistance = EditorGUILayout.Slider("Min stroke distance", minStrokeDistance, 0.1f, 10f);
        minStrokeTime = EditorGUILayout.Slider("Min stroke time", minStrokeTime, 0.01f, 0.25f);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Random", EditorStyles.boldLabel);
        randomScale = EditorGUILayout.Vector2Field("Scale (min,max)", randomScale);
        randomYaw = EditorGUILayout.Toggle("Random Y rotation", randomYaw);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Filters", EditorStyles.boldLabel);
        paintMask = LayerMaskField("Paint Mask", paintMask);
        includeTriggers = EditorGUILayout.Toggle("Include Triggers", includeTriggers);
        alignToNormal = EditorGUILayout.Toggle("Align to surface normal", alignToNormal);
        maxSlope = EditorGUILayout.Slider("Max slope (deg)", maxSlope, 0f, 89f);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Raycast Robustness", EditorStyles.boldLabel);
        hitBackfaces = EditorGUILayout.Toggle("Hit Backfaces (Planes)", hitBackfaces);
        raycastMaxDistance = EditorGUILayout.FloatField("Max Ray Distance", raycastMaxDistance);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Parent", EditorStyles.boldLabel);
        parentForInstances = (Transform)EditorGUILayout.ObjectField("Parent", parentForInstances, typeof(Transform), true);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Debug", EditorStyles.boldLabel);
        showHitInfo = EditorGUILayout.Toggle("Show hit info", showHitInfo);

        so.ApplyModifiedProperties();

        EditorGUILayout.Space(10);
        EditorGUILayout.HelpBox(
            "Uso:\n" +
            "- SHIFT + Click Izq = pintar\n" +
            "- SHIFT + Arrastrar = pintar continuo (optimizado)\n" +
            "- Requiere Colliders en las superficies (TerrainCollider / MeshCollider / BoxCollider...)\n",
            MessageType.Info);
    }

    private void DuringSceneGUI(SceneView sv)
    {
        Event e = Event.current;

        // 1) Ray desde mouse
        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);

        // 2) Raycast robusto (backfaces + triggers opcional)
        var oldBackfaces = Physics.queriesHitBackfaces;
        if (hitBackfaces) Physics.queriesHitBackfaces = true;

        QueryTriggerInteraction qti = includeTriggers ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore;

        hasHit = Physics.Raycast(ray, out RaycastHit hit, raycastMaxDistance, paintMask, qti);

        if (hitBackfaces) Physics.queriesHitBackfaces = oldBackfaces;

        if (hasHit)
        {
            hitPos = hit.point;
            hitNormal = hit.normal;
        }

        // 3) Gizmo del brush
        if (hasHit)
        {
            Handles.color = new Color(0f, 1f, 0f, 0.18f);
            Handles.DrawSolidDisc(hitPos, hitNormal, brushRadius);

            Handles.color = new Color(0f, 1f, 0f, 1f);
            Handles.DrawWireDisc(hitPos, hitNormal, brushRadius);

            if (showHitInfo)
            {
                Handles.Label(hitPos + hitNormal * 0.2f,
                    $"Hit: {hit.collider.name}\nLayer: {LayerMask.LayerToName(hit.collider.gameObject.layer)}");
            }
        }

        // 4) Input
        bool shift = e.shift;
        bool lmbDown = e.type == EventType.MouseDown && e.button == 0;
        bool lmbDrag = e.type == EventType.MouseDrag && e.button == 0;
        bool lmbUp = e.type == EventType.MouseUp && e.button == 0;

        if (shift && lmbDown && hasHit)
        {
            painting = true;
            lastStrokePos = hitPos;
            lastStrokeTime = EditorApplication.timeSinceStartup;
            PaintStrokeAt(hitPos, hitNormal);
            e.Use();
        }
        else if (shift && lmbDrag && painting && hasHit)
        {
            // Optimización: spacing por distancia y tiempo
            double now = EditorApplication.timeSinceStartup;
            float dist = Vector3.Distance(lastStrokePos, hitPos);

            if (dist >= minStrokeDistance && (now - lastStrokeTime) >= minStrokeTime)
            {
                lastStrokePos = hitPos;
                lastStrokeTime = now;
                PaintStrokeAt(hitPos, hitNormal);
            }
            e.Use();
        }
        else if (lmbUp)
        {
            painting = false;
        }

        if (shift)
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
    }

    private void PaintStrokeAt(Vector3 centerPos, Vector3 centerNormal)
    {
        if (prefabs == null || prefabs.Length == 0) return;

        float centerSlope = Vector3.Angle(centerNormal, Vector3.up);
        if (centerSlope > maxSlope) return;

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();

        QueryTriggerInteraction qti = includeTriggers ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore;

        for (int i = 0; i < countPerStroke; i++)
        {
            GameObject prefab = prefabs[Random.Range(0, prefabs.Length)];
            if (prefab == null) continue;

            Vector2 r = Random.insideUnitCircle * brushRadius;

            // Tiramos ray desde arriba hacia abajo para adaptarse a montañas
            Vector3 start = centerPos + new Vector3(r.x, 100f, r.y);

            var oldBackfaces = Physics.queriesHitBackfaces;
            if (hitBackfaces) Physics.queriesHitBackfaces = true;

            bool ok = Physics.Raycast(start, Vector3.down, out RaycastHit h, 250f, paintMask, qti);

            if (hitBackfaces) Physics.queriesHitBackfaces = oldBackfaces;

            if (!ok) continue;

            float slope = Vector3.Angle(h.normal, Vector3.up);
            if (slope > maxSlope) continue;

            Quaternion rot = Quaternion.identity;

            // Recomendación: árboles normalmente NO alinearlos a normal (para que no se inclinen)
            if (alignToNormal)
                rot = Quaternion.FromToRotation(Vector3.up, h.normal);

            if (randomYaw)
                rot *= Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            Vector3 pos = h.point + h.normal * yOffset;

            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(go, "Paint Vegetation");

            go.transform.position = pos;
            go.transform.rotation = rot;

            float s = Random.Range(randomScale.x, randomScale.y);
            go.transform.localScale = Vector3.one * s;

            if (parentForInstances != null)
                go.transform.SetParent(parentForInstances, true);
        }

        Undo.CollapseUndoOperations(group);
    }

    private static LayerMask LayerMaskField(string label, LayerMask selected)
    {
        var layers = new System.Collections.Generic.List<string>();
        var layerNumbers = new System.Collections.Generic.List<int>();

        for (int i = 0; i < 32; i++)
        {
            string layerName = LayerMask.LayerToName(i);
            if (!string.IsNullOrEmpty(layerName))
            {
                layers.Add(layerName);
                layerNumbers.Add(i);
            }
        }

        int maskWithoutEmpty = 0;
        for (int i = 0; i < layerNumbers.Count; i++)
        {
            int layerNumber = layerNumbers[i];
            if (((1 << layerNumber) & selected.value) != 0)
                maskWithoutEmpty |= (1 << i);
        }

        maskWithoutEmpty = EditorGUILayout.MaskField(label, maskWithoutEmpty, layers.ToArray());

        int mask = 0;
        for (int i = 0; i < layerNumbers.Count; i++)
        {
            if ((maskWithoutEmpty & (1 << i)) != 0)
                mask |= (1 << layerNumbers[i]);
        }

        selected.value = mask;
        return selected;
    }
}
