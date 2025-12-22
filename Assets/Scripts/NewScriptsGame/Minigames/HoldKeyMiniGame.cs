using UnityEngine;
using UnityEngine.InputSystem;
using System;

public class HoldKeyMiniGame : MonoBehaviour, IMiniGame
{
    [Header("Config")]
    public Key key = Key.E;
    public float holdTime = 2f;

    float t;
    bool running;

    Action<float> onProgress;
    Action<MiniGameResult> onFinished;

    public void Begin(
        MiniGameContext ctx,
        Action<float> onProgress01,
        Action<MiniGameResult> onFinished)
    {
        this.onProgress = onProgress01;
        this.onFinished = onFinished;

        t = 0f;
        running = true;

        onProgress?.Invoke(0f);
    }

    void Update()
    {
        if (!running) return;

        var kb = Keyboard.current;
        if (kb == null) return;

        // cancelar
        if (kb.escapeKey.wasPressedThisFrame)
        {
            running = false;
            onFinished?.Invoke(MiniGameResult.Cancel);
            return;
        }

        if (kb[key].isPressed)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / holdTime);
            onProgress?.Invoke(p);

            if (p >= 1f)
            {
                running = false;
                onFinished?.Invoke(MiniGameResult.Success);
            }
        }
    }

    public void ForceClose()
    {
        running = false;
    }
}
