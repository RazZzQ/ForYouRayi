using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class NamedSfx
{
    public string id;
    public AudioClip clip;
}

[Serializable]
public class NamedVfx
{
    public string id;
    public GameObject prefab;
}

[CreateAssetMenu(fileName = "DialogueTagLibrary", menuName = "Dialogue/DialogueTagLibrary")]
public class DialogueTagLibrary : ScriptableObject
{
    public List<NamedSfx> sfx = new();
    public List<NamedVfx> vfx = new();

    public AudioClip GetSfx(string id)
    {
        for (int i = 0; i < sfx.Count; i++)
            if (string.Equals(sfx[i].id, id, StringComparison.OrdinalIgnoreCase))
                return sfx[i].clip;
        return null;
    }

    public GameObject GetVfx(string id)
    {
        for (int i = 0; i < vfx.Count; i++)
            if (string.Equals(vfx[i].id, id, StringComparison.OrdinalIgnoreCase))
                return vfx[i].prefab;
        return null;
    }
}
