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

    [Header("Random")]
    public Vector2 randomScale = new Vector2(0.9f, 1.2f);
    public bool randomYaw = true;

    [Header("Placement Filters")]
    public bool alignToNormal = false;
    public float maxSlope = 45f; // degrees
    public LayerMask paintMask = ~0;

    [Header("Parenting")]
    public Transform parentForInstances;

    private bool painting;
    private Vector3 hitPos;
    private Vector3 hitNormal;
    private bool hasHit;

    [MenuItem("Tools/Tree Painter")]
    public static void Open()
    {
        var w = GetWindow<TreePainterTool>("Tree Painter");
        w.minSize = new Vector2(320, 420);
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
        EditorGUILayout.LabelField("Prefabs", EditorStyles.boldLabel);
        SerializedObject so = new SerializedObject(this);
        SerializedProperty p = so.FindProperty("prefabs");
        EditorGUILayout.PropertyField(p, true);
        so.ApplyModifiedProperties();

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Brush", EditorStyles.boldLabel);
        brushRadius = EditorGUILayout.Slider("Radius", brushRadius, 0.2f, 50f);
        countPerStroke = EditorGUILayout.IntSlider("Count per stroke", countPerStroke, 1, 100);
        yOffset = EditorGUILayout.FloatField("Y Offset", yOffset);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Random", EditorStyles.boldLabel);
        randomScale = EditorGUILayout.Vector2Field("Scale (min,max)", randomScale);
        randomYaw = EditorGUILayout.Toggle("Random Y rotation", randomYaw);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Filters", EditorStyles.boldLabel);
        paintMask = LayerMaskField("Paint Mask", paintMask);
        alignToNormal = EditorGUILayout.Toggle("Align to surface normal", alignToNormal);
        maxSlope = EditorGUILayout.Slider("Max slope (deg)", maxSlope, 0f, 89f);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Parent", EditorStyles.boldLabel);
        parentForInstances = (Transform)EditorGUILayout.ObjectField("Parent", parentForInstances, typeof(Transform), true);

        EditorGUILayout.Space(12);
        EditorGUILayout.HelpBox(
            "Uso:\n" +
            "- Mantén SHIFT y haz Click Izquierdo para pintar.\n" +
            "- SHIFT + arrastrar para pintar continuo.\n" +
            "- Se proyecta a la superficie (terreno o mallas) con raycast.\n",
            MessageType.Info);

        if (GUILayout.Button("Borrar (Undo) último stroke"))
        {
            // Undo ya sirve. Esto es solo un recordatorio visual.
            Debug.Log("Usa Ctrl+Z para deshacer.");
        }
    }

    private void DuringSceneGUI(SceneView sv)
    {
        Event e = Event.current;

        // Raycast desde mouse a escena
        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 10000f, paintMask))
        {
            hasHit = true;
            hitPos = hit.point;
            hitNormal = hit.normal;
        }
        else
        {
            hasHit = false;
        }

        // Dibujar gizmo del brush
        if (hasHit)
        {
            Handles.color = new Color(0f, 1f, 0f, 0.25f);
            Handles.DrawSolidDisc(hitPos, hitNormal, brushRadius);

            Handles.color = new Color(0f, 1f, 0f, 1f);
            Handles.DrawWireDisc(hitPos, hitNormal, brushRadius);
        }

        // Pintado con SHIFT + LMB
        bool shift = e.shift;
        bool lmbDown = e.type == EventType.MouseDown && e.button == 0;
        bool lmbDrag = e.type == EventType.MouseDrag && e.button == 0;
        bool lmbUp = e.type == EventType.MouseUp && e.button == 0;

        if (shift && lmbDown && hasHit)
        {
            painting = true;
            PaintStroke();
            e.Use();
        }
        else if (shift && lmbDrag && painting && hasHit)
        {
            PaintStroke();
            e.Use();
        }
        else if (lmbUp)
        {
            painting = false;
        }

        // Evitar seleccionar cosas al pintar
        if (shift)
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
    }

    private void PaintStroke()
    {
        if (prefabs == null || prefabs.Length == 0) return;

        // filtro por pendiente
        float slopeDeg = Vector3.Angle(hitNormal, Vector3.up);
        if (slopeDeg > maxSlope) return;

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();

        for (int i = 0; i < countPerStroke; i++)
        {
            GameObject prefab = prefabs[Random.Range(0, prefabs.Length)];
            if (prefab == null) continue;

            Vector2 r = Random.insideUnitCircle * brushRadius;
            Vector3 candidate = hitPos + new Vector3(r.x, 50f, r.y);

            // Raycast hacia abajo para adaptarse a montañas
            if (!Physics.Raycast(candidate, Vector3.down, out RaycastHit h, 200f, paintMask))
                continue;

            float localSlope = Vector3.Angle(h.normal, Vector3.up);
            if (localSlope > maxSlope) continue;

            Quaternion rot = Quaternion.identity;

            if (alignToNormal)
            {
                rot = Quaternion.FromToRotation(Vector3.up, h.normal);
            }

            if (randomYaw)
            {
                rot *= Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }

            Vector3 pos = h.point + h.normal * yOffset;

            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(go, "Paint Trees");

            go.transform.position = pos;
            go.transform.rotation = rot;

            float s = Random.Range(randomScale.x, randomScale.y);
            go.transform.localScale = Vector3.one * s;

            if (parentForInstances != null)
                go.transform.SetParent(parentForInstances, true);
        }

        Undo.CollapseUndoOperations(group);
    }

    // Helper para LayerMask en Editor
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
