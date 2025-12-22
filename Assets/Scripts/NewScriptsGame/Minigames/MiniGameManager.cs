using UnityEngine;
using System;

public class MiniGameManager : MonoBehaviour
{
    public static MiniGameManager I { get; private set; }

    [Header("Data")]
    public MiniGameDatabase database;

    [Header("UI")]
    public MiniGameUI ui;

    [Header("Runtime Parent (opcional)")]
    public Transform miniGameSpawnParent;

    [SerializeField] private NewPlayerController player;
    [SerializeField] private bool lockPlayerWhileMiniGame = true;
    private GameObject runningGO;
    private IMiniGame runningGame;
    private Action<MiniGameResult> onComplete;
    private Action<float> onProgress;

    private void Awake()
    {
        if (I != null) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);
    }

    public void PlayRandom(MiniGameContext ctx, Action<float> progress01, Action<MiniGameResult> complete)
    {
        if (runningGame != null) return;

        onComplete = complete;
        onProgress = progress01;

        var candidates = database.Filter(ctx);
        var chosen = database.PickWeightedRandom(candidates);
        if (chosen == null)
        {
            complete?.Invoke(MiniGameResult.Cancel);
            return;
        }
        
        EnterUIMode();
        // 1) Mostrar intro (cómo se juega)
        ui.ShowIntro(
            chosen.displayName,
            chosen.howToPlay,
            start: () => StartChosen(chosen, ctx),
            cancel: () => Finish(MiniGameResult.Cancel)
        );
    }

    private void StartChosen(MiniGameDefinition def, MiniGameContext ctx)
    {
        ui.Hide();

        runningGO = Instantiate(def.miniGamePrefab, miniGameSpawnParent ? miniGameSpawnParent : transform);
        runningGame = runningGO.GetComponent<IMiniGame>();

        if (runningGame == null)
        {
            Debug.LogError($"[MiniGameManager] Prefab {def.name} no tiene componente IMiniGame.");
            Destroy(runningGO);
            runningGO = null;
            Finish(MiniGameResult.Cancel);
            return;
        }

        runningGame.Begin(
            ctx,
            p => onProgress?.Invoke(p),
            r => Finish(r)
        );
    }

    public void Finish(MiniGameResult result)
    {
        // Cerrar minijuego actual
        if (runningGame != null)
            runningGame.ForceClose();

        if (runningGO != null)
            Destroy(runningGO);

        runningGame = null;
        runningGO = null;

        ui.Hide();

        ExitUIMode();

        var cb = onComplete;
        onComplete = null;
        onProgress = null;


        cb?.Invoke(result);
    }

    private void EnterUIMode()
    {
        if (lockPlayerWhileMiniGame && player != null)
            player.SetControlEnabled(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ExitUIMode()
    {
        if (lockPlayerWhileMiniGame && player != null)
            player.SetControlEnabled(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
