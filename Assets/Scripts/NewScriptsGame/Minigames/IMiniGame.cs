using UnityEngine;
using System;

public interface IMiniGame
{
    void Begin(MiniGameContext ctx, Action<float> onProgress01, Action<MiniGameResult> onFinished);
    void ForceClose();
}
