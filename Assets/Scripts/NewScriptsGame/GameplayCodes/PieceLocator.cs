using UnityEngine;

public class PieceLocator : MonoBehaviour
{
    public ParticleSystem particles;
    public Light glow;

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
