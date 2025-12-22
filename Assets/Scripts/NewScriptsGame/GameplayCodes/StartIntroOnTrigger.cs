using UnityEngine;

public class StartIntroOnTrigger : MonoBehaviour
{
    public IntroController intro;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        intro.StartIntro();
        gameObject.SetActive(false);
    }
}
