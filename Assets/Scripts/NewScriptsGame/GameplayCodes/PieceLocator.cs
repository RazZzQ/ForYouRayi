using UnityEngine;

public class PieceLocator : MonoBehaviour
{
    public ParticleSystem particles;
    public Light glow;
    [Header("Default Color")]
    public Color activeColor = Color.cyan;
    void Awake()
    {
        // Buscar automáticamente en los hijos si no están asignados
        if (!particles)
        {
            particles = GetComponentInChildren<ParticleSystem>(true);
        }

        if (!glow)
        {
            glow = GetComponentInChildren<Light>(true);
        }
    }
    void Start()
    {
        // Por defecto el objeto está suelto → se activa
        Activate(activeColor);
    }
    public void Activate(Color c)
    {
        if (particles)
        {
            var main = particles.main;
            main.startColor = c;
            particles.Play();
        }

        if (glow)
        {
            glow.color = c;
            glow.enabled = true;
        }
    }

    public void Deactivate()
    {
        if (particles) particles.Stop();
        if (glow) glow.enabled = false;
    }
}
