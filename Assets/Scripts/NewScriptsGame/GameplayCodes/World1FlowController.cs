using System;
using UnityEngine;
using UnityEngine.Events;

public enum World1FlowState
{
    Awakening,
    InvestigateFracture,
    PortalArrival,
    TalkToSpirit,
    CollectPieces,
    ReturnToSpirit,
    PortalAssembly,
    PortalReady
}

public class World1FlowController : MonoBehaviour
{
    [Header("Quest References")]
    [SerializeField] private QuestDefinition investigateFractureQuest;
    [SerializeField] private QuestDefinition collectPiecesQuest;
    [SerializeField] private QuestDefinition returnToSpiritQuest;

    [Header("Runtime")]
    [SerializeField] private World1FlowState currentState = World1FlowState.Awakening;
    [SerializeField] private bool preventStateRegression = true;
    [SerializeField] private bool debugLogs = true;

    [Header("Session Persistence")]
    [SerializeField] private bool persistStateInPlayerPrefs;
    [SerializeField] private string playerPrefsKey = "WORLD1_FLOW_STATE";

    [Header("Events")]
    public UnityEvent onInvestigateFracture;
    public UnityEvent onPortalArrival;
    public UnityEvent onTalkToSpirit;
    public UnityEvent onCollectPieces;
    public UnityEvent onReturnToSpirit;
    public UnityEvent onPortalAssembly;
    public UnityEvent onPortalReady;

    public event Action<World1FlowState, World1FlowState> OnStateChanged;
    public World1FlowState CurrentState => currentState;
    public bool CanStartPortalArrival =>
        currentState == World1FlowState.InvestigateFracture ||
        currentState == World1FlowState.PortalArrival;
    public bool CanInteractWithPieces => currentState == World1FlowState.CollectPieces;
    public bool CanStartPortalAssembly => currentState == World1FlowState.ReturnToSpirit;
    public bool IsPortalReady => currentState == World1FlowState.PortalReady;

    private QuestManager subscribedQuestManager;

    private void Awake()
    {
        if (persistStateInPlayerPrefs && PlayerPrefs.HasKey(playerPrefsKey))
        {
            int saved = PlayerPrefs.GetInt(playerPrefsKey, (int)World1FlowState.Awakening);
            currentState = (World1FlowState)Mathf.Clamp(
                saved,
                (int)World1FlowState.Awakening,
                (int)World1FlowState.PortalReady
            );
        }
    }

    private void OnEnable()
    {
        TrySubscribeQuestManager();
    }

    private void Update()
    {
        TrySubscribeQuestManager();
    }

    private void OnDisable()
    {
        if (subscribedQuestManager != null)
            subscribedQuestManager.OnQuestCompleted -= HandleQuestCompleted;
        subscribedQuestManager = null;
    }

    public void NotifyAwakeningComplete() => AdvanceTo(World1FlowState.InvestigateFracture);

    public void NotifyPortalArrivalStarted()
    {
        if (!CanStartPortalArrival && currentState != World1FlowState.PortalArrival)
        {
            WarnRejected("PortalArrival");
            return;
        }
        AdvanceTo(World1FlowState.PortalArrival);
    }

    public void NotifySpiritAvailable() => AdvanceTo(World1FlowState.TalkToSpirit);
    public void NotifyCollectQuestStarted() => AdvanceTo(World1FlowState.CollectPieces);
    public void NotifyReturnToSpirit() => AdvanceTo(World1FlowState.ReturnToSpirit);

    public void NotifyPortalAssemblyStarted()
    {
        if (!CanStartPortalAssembly && currentState != World1FlowState.PortalAssembly)
        {
            WarnRejected("PortalAssembly");
            return;
        }
        AdvanceTo(World1FlowState.PortalAssembly);
    }

    public void NotifyPortalReady() => AdvanceTo(World1FlowState.PortalReady);

    public bool CanInteractWithSpirit()
    {
        return currentState == World1FlowState.TalkToSpirit ||
               currentState == World1FlowState.CollectPieces ||
               currentState == World1FlowState.ReturnToSpirit;
    }

    public bool IsQuestExpected(QuestDefinition quest)
    {
        if (quest == null) return false;
        return (currentState == World1FlowState.InvestigateFracture && quest == investigateFractureQuest) ||
               (currentState == World1FlowState.CollectPieces && quest == collectPiecesQuest) ||
               (currentState == World1FlowState.ReturnToSpirit && quest == returnToSpiritQuest);
    }

    public void ResetFlowForTesting()
    {
        World1FlowState previous = currentState;
        currentState = World1FlowState.Awakening;
        PlayerPrefs.DeleteKey(playerPrefsKey);
        OnStateChanged?.Invoke(previous, currentState);
    }

    private void HandleQuestCompleted()
    {
        if (QuestManager.I == null) return;

        if (QuestManager.I.ActiveQuest == investigateFractureQuest)
            AdvanceTo(World1FlowState.PortalArrival);
        else if (QuestManager.I.ActiveQuest == collectPiecesQuest)
            AdvanceTo(World1FlowState.ReturnToSpirit);
    }

    private void AdvanceTo(World1FlowState next)
    {
        if (next == currentState) return;
        if (preventStateRegression && next < currentState)
        {
            WarnRejected(next.ToString());
            return;
        }

        World1FlowState previous = currentState;
        currentState = next;

        if (persistStateInPlayerPrefs)
        {
            PlayerPrefs.SetInt(playerPrefsKey, (int)currentState);
            PlayerPrefs.Save();
        }

        InvokeStateEvent(currentState);
        OnStateChanged?.Invoke(previous, currentState);

        if (debugLogs)
            Debug.Log($"[World1FlowController] {previous} -> {currentState}", this);
    }

    private void InvokeStateEvent(World1FlowState state)
    {
        switch (state)
        {
            case World1FlowState.InvestigateFracture: onInvestigateFracture?.Invoke(); break;
            case World1FlowState.PortalArrival: onPortalArrival?.Invoke(); break;
            case World1FlowState.TalkToSpirit: onTalkToSpirit?.Invoke(); break;
            case World1FlowState.CollectPieces: onCollectPieces?.Invoke(); break;
            case World1FlowState.ReturnToSpirit: onReturnToSpirit?.Invoke(); break;
            case World1FlowState.PortalAssembly: onPortalAssembly?.Invoke(); break;
            case World1FlowState.PortalReady: onPortalReady?.Invoke(); break;
        }
    }

    private void TrySubscribeQuestManager()
    {
        if (subscribedQuestManager == QuestManager.I) return;
        if (subscribedQuestManager != null)
            subscribedQuestManager.OnQuestCompleted -= HandleQuestCompleted;

        subscribedQuestManager = QuestManager.I;
        if (subscribedQuestManager != null)
            subscribedQuestManager.OnQuestCompleted += HandleQuestCompleted;
    }

    private void WarnRejected(string requested)
    {
        if (debugLogs)
            Debug.LogWarning(
                $"[World1FlowController] Transicion '{requested}' rechazada desde {currentState}.",
                this
            );
    }
}
