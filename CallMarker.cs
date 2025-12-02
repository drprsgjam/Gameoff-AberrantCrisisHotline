using UnityEngine;
using UnityEngine.Events;
using AC;

// ========== ENUMS (must be defined before use) ==========

public enum ActionListTiming
{
    BeforeDialogue,    // Run ActionList, then start dialogue (default)
    AfterDialogue,     // Start dialogue first (ActionList triggered from dialogue or manually)
    Simultaneous,      // Run ActionList and start dialogue at same time
    ActionListOnly,    // Only run ActionList, no dialogue
    DialogueOnly       // Only start dialogue, no ActionList
}

public enum CallExpiryBehavior
{
    RemoveMarker,              // Delete the marker
    DisableMarker,             // Keep marker but gray it out
    PlayFailureDialogue,       // Start failure dialogue, then remove
    RunFailureActionList,      // Run failure ActionList, then remove
    Both,                      // Play failure dialogue AND run ActionList
    DoNothing                  // Just mark as expired, keep marker visible
}

/// <summary>
/// Simplified marker for direct story events and calls
/// Click triggers ActionList and/or Dialogue directly without UI popup
/// </summary>
public class CallMarker : BaseMarker
{
    [Header("=== CALL SPECIFIC ===")]
    [Tooltip("Auto-load ActionLists based on CallID naming convention")]
    public bool autoLoadActionLists = true;
    [Tooltip("Dialogue System conversation to start on success (usually matches markerID)")]
    public string dialogueConversation;
    
    [Tooltip("Dialogue conversation to start on timer expiry/failure")]
    public string failureDialogueConversation;
    
    [Header("=== ACTIONLIST SETTINGS ===")]
    [Tooltip("ActionList to run on successful click (auto-loaded as '{markerID}_success')")]
    public ActionListAsset successActionList;
    
    [Tooltip("ActionList to run on timer expiry/failure (auto-loaded as '{markerID}_failure')")]
    public ActionListAsset failureActionList;
    
    [Header("=== BEHAVIOR OPTIONS ===")]
    [Tooltip("Run ActionList before or after starting dialogue")]
    public ActionListTiming actionListTiming = ActionListTiming.BeforeDialogue;
    
    [Tooltip("Start dialogue automatically (if false, ActionList must trigger it)")]
    public bool autoStartDialogue = true;
    
    [Header("=== CALL BEHAVIOR ===")]
    [Tooltip("Remove marker immediately after click")]
    public bool removeAfterClick = true;
    
    [Tooltip("Delay before removing marker (seconds, allows ActionList/Dialogue to start)")]
    public float removalDelay = 0.5f;
    
    [Tooltip("Pause timer during dialogue")]
    public bool pauseTimerDuringDialogue = true;
    
    [Header("=== EXPIRY BEHAVIOR ===")]
    [Tooltip("What happens when timer expires")]
    public CallExpiryBehavior expiryBehavior = CallExpiryBehavior.PlayFailureDialogue;
    
    [Tooltip("Penalty to apply on expiry (e.g., reputation loss)")]
    public int expiryPenalty = 10;
    
    [Tooltip("AC Global Variable name for penalty (leave empty to skip)")]
    public string penaltyVariableName = "Reputation";
    
    [Header("=== VISUAL FEEDBACK ===")]
    [Tooltip("Icon sprite to use for this call type")]
    public Sprite callIcon;
    
    [Tooltip("Change sprite on expiry")]
    public Sprite expiredIcon;
    
    [Header("=== CALL EVENTS ===")]
    public UnityEvent onCallAnswered;
    public UnityEvent onCallMissed;
    public UnityEvent onCallCompleted;
    
    // Private tracking
    private bool callAnswered = false;
    private bool dialogueStarted = false;
    
    // EMPTY - wait for initialization
    protected override void Start()
    {
        // Empty - wait for manual initialization from spawner
    }
    
    // OVERRIDE InitializeMarker instead of Start
    public override void InitializeMarker()
    {
        // 1. Perform Call-Specific Setup using the NOW VALID markerID
        
        // Auto-load ActionLists based on markerID
        if (autoLoadActionLists)
        {
            LoadActionListsByName();
        }
        
        // Set dialogue conversation to markerID if not specified
        if (string.IsNullOrEmpty(dialogueConversation))
        {
            dialogueConversation = markerID;
        }
        
        // Set failure dialogue to markerID + "_failure" if not specified
        if (string.IsNullOrEmpty(failureDialogueConversation))
        {
            failureDialogueConversation = markerID + "_failure";
        }
        
        // Set custom icon if provided
        if (callIcon != null && markerSprite != null)
        {
            markerSprite.sprite = callIcon;
        }
        
        // Subscribe to dialogue events if needed
        if (pauseTimerDuringDialogue)
        {
            PixelCrushers.DialogueSystem.DialogueManager.instance.conversationStarted += OnDialogueStarted;
            PixelCrushers.DialogueSystem.DialogueManager.instance.conversationEnded += OnDialogueEnded;
        }
        
        // 2. Call Base implementation to start timer/VFX
        base.InitializeMarker();
    }
    
    void LoadActionListsByName()
    {
        // Try to load success ActionList: "{markerID}_success"
        if (successActionList == null)
        {
            string successName = markerID + "_success";
            successActionList = Resources.Load<ActionListAsset>($"ActionLists/{successName}");
            
            if (successActionList != null && showDebugLogs)
            {
                Debug.Log($"CallMarker '{displayName}': Auto-loaded success ActionList '{successName}'");
            }
        }
        
        // Try to load failure ActionList: "{markerID}_failure"
        if (failureActionList == null)
        {
            string failureName = markerID + "_failure";
            failureActionList = Resources.Load<ActionListAsset>($"ActionLists/{failureName}");
            
            if (failureActionList != null && showDebugLogs)
            {
                Debug.Log($"CallMarker '{displayName}': Auto-loaded failure ActionList '{failureName}'");
            }
        }
    }
    
    bool showDebugLogs = true; // For LoadActionListsByName
    
    void OnDestroy()
    {
        // Unsubscribe from dialogue events
        if (pauseTimerDuringDialogue && PixelCrushers.DialogueSystem.DialogueManager.instance != null)
        {
            PixelCrushers.DialogueSystem.DialogueManager.instance.conversationStarted -= OnDialogueStarted;
            PixelCrushers.DialogueSystem.DialogueManager.instance.conversationEnded -= OnDialogueEnded;
        }
    }
    
    // ========== IMPLEMENTATION OF ABSTRACT METHODS ==========
    
    protected override void HandleMarkerClick()
    {
        if (callAnswered && oneTimeClick)
        {
            Debug.Log($"Call already answered: {displayName}");
            return;
        }
        
        if (hasExpired)
        {
            Debug.Log($"Cannot answer expired call: {displayName}");
            return;
        }
        
        callAnswered = true;

         if (MarkerSpawner.Instance != null)
    {
        MarkerSpawner.Instance.PauseSystem();
    }
    
        
        Debug.Log($"Call answered: {displayName}");
        
        // Invoke event
        onCallAnswered?.Invoke();
        
        // Execute success flow based on timing preference
        switch (actionListTiming)
        {
            case ActionListTiming.BeforeDialogue:
                RunSuccessActionList();
                if (autoStartDialogue)
                {
                    Invoke(nameof(StartDialogue), 0.2f); // Small delay to let ActionList start
                }
                break;
                
            case ActionListTiming.AfterDialogue:
                if (autoStartDialogue)
                {
                    StartDialogue();
                }
                // Note: You'd need to trigger ActionList from dialogue or manually
                break;
                
            case ActionListTiming.Simultaneous:
                RunSuccessActionList();
                if (autoStartDialogue)
                {
                    StartDialogue();
                }
                break;
                
            case ActionListTiming.ActionListOnly:
                RunSuccessActionList();
                break;
                
            case ActionListTiming.DialogueOnly:
                if (autoStartDialogue)
                {
                    StartDialogue();
                }
                break;
        }
        
        // Handle removal
        if (removeAfterClick)
        {
            if (removalDelay > 0f)
            {
                Invoke(nameof(RemoveMarker), removalDelay);
            }
            else
            {
                RemoveMarker();
            }
        }
        else
        {
            // Disable further clicks
            isClickable = false;
            
            // Visual feedback
            if (markerSprite != null)
            {
                Color color = markerSprite.color;
                color.a = 0.5f;
                markerSprite.color = color;
            }
        }
    }
    
    protected override void HandleTimerExpiry()
    {
        if (callAnswered)
        {
            // Already answered, don't run failure logic
            return;
        }
        
        Debug.Log($"Call missed: {displayName} - Executing expiry behavior: {expiryBehavior}");
        
        // Apply penalty
        if (expiryPenalty > 0 && !string.IsNullOrEmpty(penaltyVariableName))
        {
            ApplyPenalty();
        }
        
        // Invoke event
        onCallMissed?.Invoke();
        
        // Execute expiry behavior
        switch (expiryBehavior)
        {
            case CallExpiryBehavior.RemoveMarker:
                RemoveMarkerWithVisualFeedback();
                break;
                
            case CallExpiryBehavior.DisableMarker:
                DisableMarker();
                break;
                
            case CallExpiryBehavior.PlayFailureDialogue:
                PlayFailureDialogue();
                RemoveMarkerWithVisualFeedback();
                break;
                
            case CallExpiryBehavior.RunFailureActionList:
                RunFailureActionList();
                RemoveMarkerWithVisualFeedback();
                break;
                
            case CallExpiryBehavior.Both:
                PlayFailureDialogue();
                RunFailureActionList();
                RemoveMarkerWithVisualFeedback();
                break;
                
            case CallExpiryBehavior.DoNothing:
                // Just mark as expired, keep marker
                isClickable = false;
                ChangeToExpiredVisual();
                break;
        }
    }
    
    // ========== ACTION METHODS ==========
    
    void StartDialogue()
    {
        if (string.IsNullOrEmpty(dialogueConversation))
        {
            Debug.LogWarning($"CallMarker '{displayName}': No dialogue conversation assigned!");
            return;
        }
        
        // Start dialogue - Dialogue System will warn if conversation doesn't exist
        PixelCrushers.DialogueSystem.DialogueManager.StartConversation(dialogueConversation);
        dialogueStarted = true;
        
        Debug.Log($"✓ Started dialogue conversation: {dialogueConversation}");
    }
    
    void RunSuccessActionList()
    {
        if (successActionList == null)
        {
            // Not an error - success ActionList is optional
            return;
        }
        
        AdvGame.RunActionListAsset(successActionList);
        Debug.Log($"✓ Ran success ActionList: {successActionList.name}");
    }
    
    void RunFailureActionList()
    {
        if (failureActionList == null)
        {
            // Not an error - failure ActionList is optional
            return;
        }
        
        AdvGame.RunActionListAsset(failureActionList);
        Debug.Log($"✓ Ran failure ActionList: {failureActionList.name}");
    }
    
    void PlayFailureDialogue()
    {
        if (string.IsNullOrEmpty(failureDialogueConversation))
        {
            Debug.LogWarning($"CallMarker '{displayName}': No failure dialogue assigned!");
            return;
        }
        
        // Start failure dialogue - Dialogue System will warn if conversation doesn't exist
        PixelCrushers.DialogueSystem.DialogueManager.StartConversation(failureDialogueConversation);
        Debug.Log($"✓ Started failure dialogue: {failureDialogueConversation}");
    }
    
    void ApplyPenalty()
    {
        try
        {
            // Try to find the variable by name
            int variableID = AC.GlobalVariables.GetVariable(penaltyVariableName).id;
            GVar variable = AC.GlobalVariables.GetVariable(variableID);
            
            if (variable != null)
            {
                if (variable.type == VariableType.Integer)
                {
                    int currentValue = variable.IntegerValue;
                    AC.GlobalVariables.SetIntegerValue(variableID, currentValue - expiryPenalty);
                    Debug.Log($"Applied penalty: -{expiryPenalty} to {penaltyVariableName} (new value: {currentValue - expiryPenalty})");
                }
                else if (variable.type == VariableType.Float)
                {
                    float currentValue = variable.FloatValue;
                    AC.GlobalVariables.SetFloatValue(variableID, currentValue - expiryPenalty);
                    Debug.Log($"Applied penalty: -{expiryPenalty} to {penaltyVariableName} (new value: {currentValue - expiryPenalty})");
                }
                else
                {
                    Debug.LogWarning($"Variable '{penaltyVariableName}' is not Integer or Float type!");
                }
            }
            else
            {
                Debug.LogWarning($"Variable '{penaltyVariableName}' not found in AC Global Variables!");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error applying penalty: {e.Message}");
        }
    }
    
    // ========== HELPER METHODS ==========
    
    void DisableMarker()
    {
        isClickable = false;
        timerActive = false;
        
        ChangeToExpiredVisual();
        
        Debug.Log($"Call marker disabled: {displayName}");
    }
    
    void ChangeToExpiredVisual()
    {
        // Change sprite if expired icon provided
        if (expiredIcon != null && markerSprite != null)
        {
            markerSprite.sprite = expiredIcon;
        }
        
        // Gray out
        if (markerSprite != null)
        {
            markerSprite.color = new Color(0.5f, 0.5f, 0.5f, 0.7f);
        }
        
        // Hide timer ring
        if (timerRing != null)
        {
            timerRing.gameObject.SetActive(false);
        }
    }
    
    void RemoveMarkerWithVisualFeedback()
    {
        // Simple fade out without LeanTween dependency
        if (markerSprite != null)
        {
            StartCoroutine(FadeOutAndDestroy());
        }
        else
        {
            RemoveMarker();
        }
    }
    
    System.Collections.IEnumerator FadeOutAndDestroy()
    {
        float duration = 0.5f;
        float elapsed = 0f;
        Color startColor = markerSprite.color;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(startColor.a, 0f, elapsed / duration);
            markerSprite.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
            yield return null;
        }
        
        RemoveMarker();
    }
    
    void OnDialogueStarted(Transform actor)
    {
        // Check if this is our dialogue
        if (dialogueStarted && pauseTimerDuringDialogue && hasTimer)
        {
            PauseTimer();
            Debug.Log($"Paused timer for {displayName} during dialogue");
        }
    }
    
    void OnDialogueEnded(Transform actor)
    {
        if (dialogueStarted && pauseTimerDuringDialogue && hasTimer && !hasExpired)
        {
            ResumeTimer();
            dialogueStarted = false;
            if (MarkerSpawner.Instance != null)
        {
            MarkerSpawner.Instance.ResumeSystem();
        }
            Debug.Log($"Resumed timer for {displayName} after dialogue");
        }
        
        // Mark as completed
        onCallCompleted?.Invoke();
    }
    
    // ========== PUBLIC API ==========
    
    /// <summary>
    /// Manually answer the call (useful for scripted events)
    /// </summary>
    public void AnswerCall()
    {
        if (!callAnswered && !hasExpired)
        {
            OnMarkerClick();
        }
    }
    
    /// <summary>
    /// Manually cancel/dismiss the call
    /// </summary>
    public void DismissCall()
    {
        if (!hasExpired)
        {
            HandleTimerExpiry();
        }
    }
    
    /// <summary>
    /// Check if call was answered
    /// </summary>
    public bool WasAnswered()
    {
        return callAnswered;
    }
    
    // ========== DEBUG ==========
#if UNITY_EDITOR       
    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        
        // Draw call type label
        if (Application.isPlaying)
        {
            string status = callAnswered ? "ANSWERED" : (hasExpired ? "MISSED" : "ACTIVE");
            string actionInfo = successActionList != null ? $"\n✓ Success AL" : "";
            actionInfo += failureActionList != null ? $"\n✗ Failure AL" : "";
            
            UnityEditor.Handles.Label(transform.position + Vector3.up * 2.5f, 
                $"{displayName}\nDialogue: {dialogueConversation}\nStatus: {status}{actionInfo}");
        }
        else
        {
            // In edit mode, show what will be auto-loaded
            string info = $"{displayName}\nID: {markerID}";
            if (autoLoadActionLists)
            {
                info += $"\n(Auto-loads: {markerID}_success, {markerID}_failure)";
            }
            UnityEditor.Handles.Label(transform.position + Vector3.up * 2.5f, info);
        }
    }
    #endif

}