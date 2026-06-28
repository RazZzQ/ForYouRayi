using UnityEngine;

public class PieceLocator : MonoBehaviour
{
    public ParticleSystem particles;
    private ParticleSystem[] particleSystems;
    private Light[] lights;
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

        particleSystems = GetComponentsInChildren<ParticleSystem>(true);
        lights = GetComponentsInChildren<Light>(true);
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
            particles.gameObject.SetActive(true);
            var main = particles.main;
            main.startColor = c;
            particles.Play();
        }

        if (particleSystems != null)
        {
            foreach (var ps in particleSystems)
            {
                if (ps == null || ps == particles) continue;
                ps.gameObject.SetActive(true);
                var main = ps.main;
                main.startColor = c;
                ps.Play();
            }
        }

        if (glow)
        {
            glow.color = c;
            glow.enabled = true;
        }

        if (lights != null)
        {
            foreach (var lightSource in lights)
            {
                if (lightSource == null || lightSource == glow) continue;
                lightSource.color = c;
                lightSource.enabled = true;
            }
        }
    }

    public void Deactivate()
    {
        if (particles)
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.gameObject.SetActive(false);
        }

        if (particleSystems != null)
        {
            foreach (var ps in particleSystems)
            {
                if (ps == null || ps == particles) continue;
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.gameObject.SetActive(false);
            }
        }

        if (glow) glow.enabled = false;

        if (lights != null)
        {
            foreach (var lightSource in lights)
            {
                if (lightSource == null || lightSource == glow) continue;
                lightSource.enabled = false;
            }
        }
    }
}
