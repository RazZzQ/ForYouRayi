using UnityEngine;
using TMPro;
public class DialogueViewWorld : MonoBehaviour
{
    public GameObject root;
    public TMP_Text text3D;

    [Header("Follow")]
    public Transform followTarget;            // cabeza del NPC
    public Vector3 offset = new Vector3(0, 2.2f, 0);

    [Header("Billboard")]
    public Transform lookAt;                  // cámara

    public bool IsVisible => root != null && root.activeSelf;

    private void LateUpdate()
    {
        if (root == null || !root.activeSelf) return;

        if (followTarget != null)
            transform.position = followTarget.position + offset;

        if (lookAt == null && Camera.main != null)
            lookAt = Camera.main.transform;

        if (lookAt != null)
        {
            Vector3 dir = (transform.position - lookAt.position);
            transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    public void Show() => root.SetActive(true);

    public void Hide()
    {
        root.SetActive(false);
        followTarget = null;
        if (text3D != null) text3D.text = "";
    }

    public void SetSpeakerAndClear(string speakerName, bool isPlayer)
    {
        // speaker en 3D lo incluimos al inicio de la línea
        text3D.text = $"<b>{speakerName}</b>\n";
    }

    public void AppendChar(char c)
    {
        text3D.text += c;
    }

    public void SetFullText(string speakerName, string body)
    {
        text3D.text = $"<b>{speakerName}</b>\n{body}";
    }
}
