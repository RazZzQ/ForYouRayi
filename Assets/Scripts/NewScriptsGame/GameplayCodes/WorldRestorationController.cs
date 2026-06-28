using System;
using System.Collections.Generic;
using UnityEngine;

public class WorldRestorationController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private World1FlowController world1Flow;
    [SerializeField] private List<WorldRestorationStage> stages = new();

    [Header("Runtime")]
    [SerializeField] private bool prepareStagesOnAwake = true;
    [SerializeField] private bool debugLogs = true;

    private readonly HashSet<string> collectedPieceIds =
        new(StringComparer.OrdinalIgnoreCase);

    public int CollectedPieceCount => collectedPieceIds.Count;

    private void Awake()
    {
        if (world1Flow == null)
            world1Flow = FindFirstObjectByType<World1FlowController>();

        RefreshStages();
        if (prepareStagesOnAwake)
            for (int i = 0; i < stages.Count; i++)
                stages[i]?.PrepareHidden();
    }

    private void OnEnable()
    {
        if (world1Flow != null)
            world1Flow.OnStateChanged += HandleWorldStateChanged;
    }

    private void OnDisable()
    {
        if (world1Flow != null)
            world1Flow.OnStateChanged -= HandleWorldStateChanged;
    }

    public void RefreshStages()
    {
        stages.Clear();
        stages.AddRange(GetComponentsInChildren<WorldRestorationStage>(true));
        stages.Sort((a, b) => a.RequiredPieceCount.CompareTo(b.RequiredPieceCount));
    }

    public void NotifyPieceCollected(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId) || !collectedPieceIds.Add(itemId))
            return;

        ActivateEligibleStages(false);

        if (debugLogs)
            Debug.Log(
                $"[WorldRestorationController] Restauracion {CollectedPieceCount}/6 por '{itemId}'.",
                this
            );
    }

    private void HandleWorldStateChanged(World1FlowState previous, World1FlowState current)
    {
        if (current == World1FlowState.PortalReady)
            ActivateEligibleStages(true);
    }

    private void ActivateEligibleStages(bool portalReady)
    {
        for (int i = 0; i < stages.Count; i++)
        {
            WorldRestorationStage stage = stages[i];
            if (stage == null || stage.IsActivated)
                continue;

            bool shouldActivate = stage.ActivateWhenPortalReady
                ? portalReady
                : CollectedPieceCount >= stage.RequiredPieceCount;

            if (shouldActivate)
                StartCoroutine(stage.Reveal());
        }
    }
}
