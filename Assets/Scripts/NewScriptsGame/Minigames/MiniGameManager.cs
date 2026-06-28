using UnityEngine;
using System;
using UnityEngine.InputSystem;
public class MiniGameManager : MonoBehaviour
{
    public static MiniGameManager I { get; private set; }

    [Header("Data")]
    public MiniGameDatabase database;

    [Header("UI")]
    public MiniGameUI ui;

    [Header("Runtime Parent (opcional)")]
    public Transform miniGameSpawnParent;

    [Header("Player / Input")]
    [SerializeField] private NewPlayerController player;
    [SerializeField] private PlayerInput playerInput;

    [Tooltip("Action Map normal del jugador (Move/Look/Inventory, etc).")]
    [SerializeField] private string playerMapName = "Player";

    [Tooltip("Action Map de minijuegos (Submit/Cancel/etc).")]
    [SerializeField] private string minigameMapName = "Minigame";
    [SerializeField] private bool lockPlayerWhileMiniGame = true;

    private GameObject runningGO;
    private IMiniGame runningGame;
    private Action<MiniGameResult> onComplete;
    private Action<float> onProgress;
    private bool sessionActive;

    public event Action<MiniGameDefinition> OnMiniGameStarted;
    public event Action OnMiniGameSucceeded;
    public event Action OnMiniGameFailed;
    public event Action<MiniGameResult> OnMiniGameExited;
    public bool IsRunning => sessionActive;

    private void Awake()
    {
        if (I != null) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);
    }

    public void PlayRandom(MiniGameContext ctx, Action<float> progress01, Action<MiniGameResult> complete)
    {
        if (sessionActive) return;

        sessionActive = true;
        onComplete = complete;
        onProgress = progress01;

        var candidates = database.Filter(ctx);
        var chosen = database.PickWeightedRandom(candidates);
        if (chosen == null)
        {
            sessionActive = false;
            complete?.Invoke(MiniGameResult.Cancel);
            return;
        }

        ShowIntro(chosen, ctx);
    }

    public void Play(
        string miniGameId,
        MiniGameContext ctx,
        Action<float> progress01,
        Action<MiniGameResult> complete)
    {
        if (sessionActive) return;

        MiniGameDefinition chosen = database != null ? database.Get(miniGameId) : null;
        if (chosen == null || chosen.miniGamePrefab == null)
        {
            Debug.LogWarning($"[MiniGameManager] No existe el minijuego '{miniGameId}'.", this);
            complete?.Invoke(MiniGameResult.Cancel);
            return;
        }

        sessionActive = true;
        onComplete = complete;
        onProgress = progress01;
        ShowIntro(chosen, ctx);
    }

    private void ShowIntro(MiniGameDefinition chosen, MiniGameContext ctx)
    {
        bool allowCancel = ui.cancelUses < ui.maxCancelUses; 

        EnterUIMode();
        // 1) Mostrar intro (cómo se juega)
        string how = chosen.GetHowToPlayForDifficulty(ctx.difficulty);

        ui.SetDifficultyLabel(chosen.GetBand(ctx.difficulty).ToString());
        ui.ShowIntro(chosen.displayName, 
        how, 
        start: () => StartChosen(chosen, ctx), 
        cancel: () => {
            // ✅ Cuenta intentos SOLO cuando el usuario cancela
            ui.cancelUses++;

            // Si tú quieres que “cancelar” sea Fail (como ya lo tienes):
            Finish(MiniGameResult.Fail);
        },
        allowCancel: allowCancel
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
        OnMiniGameStarted?.Invoke(def);
    }

    public void Finish(MiniGameResult result)
    {
        // limpia router del minijuego activo (si usas el router)
        if (MinigameInputRouter.Current != null)
            MinigameInputRouter.Current = null;

        if (runningGame != null)
            runningGame.ForceClose();

        runningGame = null;
        runningGO = null;

        if(result == MiniGameResult.Success) ui.cancelUses = 0;

        ui.Hide();
        ExitUIMode();
        sessionActive = false;

        if (result == MiniGameResult.Success)
            OnMiniGameSucceeded?.Invoke();
        else if (result == MiniGameResult.Fail)
            OnMiniGameFailed?.Invoke();
        OnMiniGameExited?.Invoke(result);
        
        var cb = onComplete;
        onComplete = null;
        onProgress = null;

        cb?.Invoke(result);
    }

    private void EnterUIMode()
    {
        // 1) Bloquea el control del player (mov/look)
        if (lockPlayerWhileMiniGame && player != null)
            player.SetControlLocked(PlayerControlLockReason.Minigame, true);

        // 2) Cambia Action Map a Minigame (aquí es donde Inventory deja de funcionar)
        if (playerInput != null)
            playerInput.SwitchCurrentActionMap(minigameMapName);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ExitUIMode()
    {
        // 1) Vuelve al Action Map normal
        if (playerInput != null)
            playerInput.SwitchCurrentActionMap(playerMapName);

        // 2) Devuelve control
        if (lockPlayerWhileMiniGame && player != null)
            player.SetControlLocked(PlayerControlLockReason.Minigame, false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
