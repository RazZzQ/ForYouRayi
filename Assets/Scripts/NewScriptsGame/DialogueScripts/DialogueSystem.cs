using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Globalization;
using System;

public class DialogueSystem : MonoBehaviour
{
    [Header("Views")]
    public DialogueViewUI uiView;
    public DialogueViewWorld worldView;

    [Header("Tags")]
    public DialogueTagRegistry tagRegistry;
    public DialogueTagLibrary tagLibrary;

    [Header("Audio/VFX (optional)")]
    public AudioSource sfxSource;
    public Transform vfxSpawn;

    [Header("Player Control")]
    public NewPlayerController playerController; // tu script de movimiento (opcional)

    [Header("Typewriter")]
    public bool useTypewriter = true;
    public float defaultCharDelay = 0.03f;

    public event Action<DialogueAsset> OnDialogueEnded;
    public event Action<DialogueLine> OnLineNotify;

    private DialogueAsset current;
    private int index;
    private bool running;

    private Coroutine lineRoutine;
    private bool isTyping;
    private float currentCharDelay;
    private string fullVisibleText;
    private Transform currentWorldAnchor;
    private bool notifiedThisLine;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    public bool IsRunning => running;

    // NPC inicia diálogo pasando su head transform (anchor)
    public void StartDialogue(DialogueAsset asset, Transform worldAnchor = null)
    {
        if (asset == null || asset.lines == null || asset.lines.Count == 0) return;
        if (running && !asset.canSkip) return;

        EnsurePlayerRef();
        if (current != null && current.lockPlayerControl && playerController != null)
            playerController.SetControlLocked(PlayerControlLockReason.Dialogue, false);

        StopDialogueInternal();

        current = asset;
        index = 0;
        running = true;

        currentWorldAnchor = worldAnchor;

        if (current.lockPlayerControl && playerController != null)
            playerController.SetControlLocked(PlayerControlLockReason.Dialogue, true);

        ShowLine();
    }

    // InputAction.CallbackContext
    public void OnAdvance(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed) return;
        if (!running) return;

        if (isTyping)
        {
            SkipTypewriter();
            return;
        }

        var line = current.lines[index];
        ApplyLineNotify(line);

        Next();
    }

    public void Next()
    {
        if (!running) return;

        index++;
        if (index >= current.lines.Count)
        {
            EndDialogue();
            return;
        }

        ShowLine();
    }

    public void EndDialogue()
    {
         var ended = current;
         
        StopDialogueInternal();

        EnsurePlayerRef();
        if (current != null && current.lockPlayerControl && playerController != null)
            playerController.SetControlLocked(PlayerControlLockReason.Dialogue, false);

        current = null;
        running = false;

        OnDialogueEnded?.Invoke(ended);
    }

    private void ShowLine()
    {

        if (lineRoutine != null)
        {
            StopCoroutine(lineRoutine);
            lineRoutine = null;
        }

        var line = current.lines[index];

        notifiedThisLine = false;
        // Apaga ambas vistas
        uiView.Hide();
        worldView.Hide();

        // Decide vista por línea
        if (line.showInWorld)
        {
            worldView.followTarget = currentWorldAnchor;
            worldView.Show();
            worldView.SetSpeakerAndClear(line.speakerName, line.isPlayer);
        }
        else
        {
            uiView.Show();
            uiView.SetSpeaker(line.speakerName, line.isPlayer);
            uiView.ClearBody();
        }

        if (useTypewriter)
            lineRoutine = StartCoroutine(RunLine(line));
        else
        {
            fullVisibleText = DialogueBracketTagParser.StripTags(line.text);
            SetTextInstant(line, fullVisibleText);
            TryAutoAdvance(line.autoAdvanceTime);
        }
    }

    private IEnumerator RunLine(DialogueLine line)
    {
        isTyping = true;
        currentCharDelay = defaultCharDelay;

        var tokens = DialogueBracketTagParser.Parse(line.text);

        // Texto final sin tags (para skip)
        fullVisibleText = DialogueBracketTagParser.StripTags(line.text);

        foreach (var token in tokens)
        {
            if (token.type == DialogueTokenType.Text)
            {
                foreach (char c in token.value)
                {
                    AppendChar(c);
                    yield return new WaitForSeconds(currentCharDelay);
                }
            }
            else
            {
                yield return ExecuteTag(token.value);
            }
        }

        //ApplyLineNotify(line);

        isTyping = false;
        TryAutoAdvance(line.autoAdvanceTime);
    }

    private void AppendChar(char c)
    {
        if (uiView.IsVisible) uiView.bodyText.text += c;
        if (worldView.IsVisible) worldView.AppendChar(c);
    }

    private void SetTextInstant(DialogueLine line, string body)
    {
        if (uiView.IsVisible) uiView.bodyText.text = body;
        if (worldView.IsVisible) worldView.SetFullText(line.speakerName, body);
    }

    private void SkipTypewriter()
    {
        if (lineRoutine != null)
        {
            StopCoroutine(lineRoutine);
            lineRoutine = null;
        }

        var line = current.lines[index];
        SetTextInstant(line, fullVisibleText);

        //ApplyLineNotify(line);
        
        isTyping = false;
    }

    private void TryAutoAdvance(float seconds)
    {
        if (seconds <= 0f) return;
        StartCoroutine(AutoAdvance(seconds));
    }

    private IEnumerator AutoAdvance(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (!running) yield break;
        if (isTyping) yield break;

        var line = current.lines[index];
        ApplyLineNotify(line);

        Next();
    }

    // TAGS: [[wait=0.5]] [[speed=0.02]] [[quest=interact:npc_guide]] [[sfx=click]] [[vfx=spark]]
    private IEnumerator ExecuteTag(string rawTag)
    {
        if (tagRegistry == null) yield break;

        string tag = rawTag.Trim();
        string name = tag;
        string arg = "";

        int eq = tag.IndexOf('=');
        if (eq >= 0)
        {
            name = tag.Substring(0, eq).Trim();
            arg = tag.Substring(eq + 1).Trim();
        }
        else
        {
            name = tag.Trim();
            arg = "";
        }

        if (!tagRegistry.TryGet(name, out var action))
            yield break;

        switch (action)
        {
            case DialogueTagAction.Wait:
                if (float.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out float t))
                    yield return new WaitForSeconds(t);
                yield break;

            case DialogueTagAction.Speed:
                if (float.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out float s))
                    currentCharDelay = Mathf.Max(0.001f, s);
                yield break;

            case DialogueTagAction.Quest:
                // interact:npc_guide | puzzle:puzzle_01 | collect:portal_piece:2
                if (QuestManager.I != null && !string.IsNullOrEmpty(arg))
                {
                    var parts = arg.Split(':');
                    if (parts.Length >= 2)
                    {
                        string qType = parts[0];
                        string key = parts[1];

                        if (qType == "interact") QuestManager.I.NotifyInteract(key);
                        else if (qType == "puzzle") QuestManager.I.NotifyPuzzleCompleted(key);
                        else if (qType == "collect")
                        {
                            int amt = 1;
                            if (parts.Length >= 3) int.TryParse(parts[2], out amt);
                            QuestManager.I.NotifyCollect(key, Mathf.Max(1, amt));
                        }
                    }
                }
                yield break;

            case DialogueTagAction.Sfx:
                if (tagLibrary != null && sfxSource != null && !string.IsNullOrEmpty(arg))
                {
                    var clip = tagLibrary.GetSfx(arg);
                    if (clip != null) sfxSource.PlayOneShot(clip);
                }
                yield break;

            case DialogueTagAction.Vfx:
                if (tagLibrary != null && !string.IsNullOrEmpty(arg))
                {
                    var prefab = tagLibrary.GetVfx(arg);
                    if (prefab != null)
                    {
                        var spawn = vfxSpawn != null ? vfxSpawn.position : (worldView.transform.position);
                        Instantiate(prefab, spawn, Quaternion.identity);
                    }
                }
                yield break;

            case DialogueTagAction.CameraShake:
                // Placeholder: lo conectamos luego con Cinemachine/DOTween
                yield break;
        }
    }

    private void StopDialogueInternal()
    {
        if (lineRoutine != null)
        {
            StopCoroutine(lineRoutine);
            lineRoutine = null;
        }

        isTyping = false;

        if (uiView != null) uiView.Hide();
        if (worldView != null) worldView.Hide();
    }

    private void EnsurePlayerRef()
    {
        if (playerController != null) return;

        var p = GameObject.FindWithTag("Player");
        if (p != null)
            playerController = p.GetComponent<NewPlayerController>();
    }
    private void ApplyLineNotify(DialogueLine line)
    {
        if (notifiedThisLine) return;         // ✅ evita doble
        if (line.notifyType == DialogueNotifyType.None) return;
        notifiedThisLine = true;
        OnLineNotify?.Invoke(line);

        switch (line.notifyType)
        {
            case DialogueNotifyType.QuestInteract:
                if (QuestManager.I != null)
                    QuestManager.I.NotifyInteract(line.notifyKey);
                break;

            case DialogueNotifyType.QuestPuzzleCompleted:
                if (QuestManager.I != null)
                    QuestManager.I.NotifyPuzzleCompleted(line.notifyKey);
                break;

            case DialogueNotifyType.QuestCollect:
                if (QuestManager.I != null)
                    QuestManager.I.NotifyCollect(line.notifyKey, Mathf.Max(1, line.notifyAmount));
                break;

            case DialogueNotifyType.CinematicEvent:
                break;
        }
    }
}
