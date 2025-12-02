using UnityEngine;
using UnityEngine.Events;
using AC;

/// <summary>
/// Base class for all map markers (Incidents, Calls, etc.)
/// Handles common functionality: sprite display, click detection, timer, audio/VFX
/// </summary>
public abstract class BaseMarker : MonoBehaviour
{
    [Header("=== MARKER IDENTITY ===")]
    [Tooltip("Unique identifier for this marker (matches CSV EventID or Call ID)")]
    public string markerID;
    
    [Tooltip("Display name for debugging")]
    public string displayName;
    
    [Header("=== VISUAL SETTINGS ===")]
    [Tooltip("Main marker icon sprite")]
    public SpriteRenderer markerSprite;
    
    [Tooltip("Optional glow/highlight sprite")]
    public SpriteRenderer glowSprite;
    
    [Tooltip("Color when timer is healthy")]
    public Color normalColor = Color.white;
    
    [Tooltip("Color when timer is in warning zone")]
    public Color warningColor = Color.yellow;
    
    [Tooltip("Color when timer is critical")]
    public Color criticalColor = Color.red;
    
    [Tooltip("Pulse animation on spawn")]
    public bool pulseOnSpawn = true;
    
    [Tooltip("Continuous pulse while active")]
    public bool continuousPulse = false;
    
    [Tooltip("Pulse speed multiplier")]
    public float pulseSpeed = 2f;
    
    [Header("=== TIMER SETTINGS ===")]
    [Tooltip("Does this marker have a countdown timer?")]
    public bool hasTimer = true;
    
    [Tooltip("Duration in seconds (0 = infinite)")]
    public float timerDuration = 300f; // 5 minutes default
    
    [Tooltip("Start timer immediately on spawn")]
    public bool startTimerImmediately = true;
    
    [Tooltip("Show warning color at this % remaining (0-1)")]
    [Range(0f, 1f)]
    public float warningThreshold = 0.25f;
    
    [Tooltip("Show critical color at this % remaining (0-1)")]
    [Range(0f, 1f)]
    public float criticalThreshold = 0.1f;
    
    [Tooltip("Pause timer during dialogue")]
    public bool pauseDuringDialogue = true;
    
    [Header("=== INTERACTION SETTINGS ===")]
    [Tooltip("Can this marker be clicked?")]
    public bool isClickable = true;
    
    [Tooltip("Only allow one click, then disable")]
    public bool oneTimeClick = false;
    
    [Tooltip("Require player to be nearby to interact")]
    public bool requirePlayerProximity = false;
    
    [Tooltip("Interaction range in units")]
    public float interactionRange = 2f;
    
    [Tooltip("Show hover tooltip")]
    public bool showTooltip = false;
    
    [Tooltip("Tooltip text")]
    public string tooltipText = "";
    
    [Header("=== AUDIO ===")]
    public AudioClip spawnSound;
    public AudioClip clickSound;
    public AudioClip warningSound;
    public AudioClip expireSound;
    
    [Header("=== VFX ===")]
    public GameObject spawnVFX;
    public GameObject clickVFX;
    public GameObject expireVFX;
    
    [Header("=== EVENTS ===")]
    public UnityEvent onMarkerSpawned;
    public UnityEvent onMarkerClicked;
    public UnityEvent onTimerWarning;
    public UnityEvent onTimerExpired;
    public UnityEvent onMarkerDestroyed;
    
    // Protected runtime variables
    protected float timeRemaining;
    protected bool timerActive = false;
    protected bool hasExpired = false;
    protected bool hasBeenClicked = false;
    protected TimerRing timerRing;
    protected AudioSource audioSource;
    
    // References
    protected Transform playerTransform;
    
    protected virtual void Awake()
    {
        // Get or add AudioSource
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;
        
        // Get TimerRing component
        timerRing = GetComponentInChildren<TimerRing>();
        
        // Find player
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
        }
    }
    
    // EMPTY - initialization now happens in InitializeMarker()
    protected virtual void Start()
    {
        // Leave empty - wait for manual initialization from spawner
    }
    
    // NEW METHOD: Called by MarkerSpawner after setting all properties
    public virtual void InitializeMarker()
    {
        // Initialize timer
        if (hasTimer)
        {
            timeRemaining = timerDuration;
            
            if (timerRing != null)
            {
                timerRing.Initialize(timerDuration);
            }
            
            if (startTimerImmediately)
            {
                StartTimer();
            }
        }
        else
        {
            if (timerRing != null)
            {
                timerRing.gameObject.SetActive(false);
            }
        }
        
        // Spawn effects
        OnSpawn();
    }
    
    protected virtual void Update()
    {
        // Update timer
        if (hasTimer && timerActive && !hasExpired)
        {
            UpdateTimer();
        }
        
        // Update pulse animation
        if (continuousPulse || (pulseOnSpawn && Time.time < 2f))
        {
            UpdatePulse();
        }
    }
    
    protected virtual void UpdateTimer()
    {
        // Check if should pause
        if (pauseDuringDialogue && IsDialogueActive())
        {
            return;
        }
        
        timeRemaining -= Time.deltaTime;
        
        // Update timer ring
        if (timerRing != null)
        {
            timerRing.UpdateTimer(timeRemaining);
        }
        
        // Update color based on time remaining
        UpdateMarkerColor();
        
        // Check thresholds
        float timePercent = timeRemaining / timerDuration;
        
        if (timePercent <= warningThreshold && timePercent > criticalThreshold)
        {
            OnTimerWarning();
        }
        
        // Timer expired
        if (timeRemaining <= 0f)
        {
            OnTimerExpire();
        }
    }
    
    protected virtual void UpdateMarkerColor()
    {
        if (!hasTimer || markerSprite == null) return;
        
        float timePercent = timeRemaining / timerDuration;
        Color targetColor = normalColor;
        
        if (timePercent <= criticalThreshold)
        {
            targetColor = criticalColor;
        }
        else if (timePercent <= warningThreshold)
        {
            targetColor = warningColor;
        }
        
        markerSprite.color = targetColor;
    }
    
    protected virtual void UpdatePulse()
    {
        if (markerSprite == null) return;
        
        float scale = 1f + Mathf.Sin(Time.time * pulseSpeed) * 0.1f;
        markerSprite.transform.localScale = Vector3.one * scale;
        
        if (glowSprite != null)
        {
            float alpha = 0.5f + Mathf.Sin(Time.time * pulseSpeed * 2f) * 0.5f;
            Color glowColor = glowSprite.color;
            glowColor.a = alpha;
            glowSprite.color = glowColor;
        }
    }
    
    // ========== MOUSE INTERACTION ==========
    
    protected virtual void OnMouseDown()
    {
        if (!isClickable || hasBeenClicked && oneTimeClick) return;
        
        // Check proximity requirement
        if (requirePlayerProximity && !IsPlayerInRange())
        {
            Debug.Log($"Player too far from {displayName}. Required range: {interactionRange}");
            return;
        }
        
        OnMarkerClick();
    }
    
    protected virtual void OnMouseEnter()
    {
        if (showTooltip && !string.IsNullOrEmpty(tooltipText))
        {
            // Show tooltip (implement your tooltip system here)
            Debug.Log($"Tooltip: {tooltipText}");
        }
    }
    
    protected virtual void OnMouseExit()
    {
        if (showTooltip)
        {
            // Hide tooltip
        }
    }
    
    // ========== PUBLIC METHODS ==========
    
    public virtual void StartTimer()
    {
        if (!hasTimer) return;
        
        timerActive = true;
        Debug.Log($"Timer started for {displayName}: {timerDuration} seconds");
    }
    
    public virtual void PauseTimer()
    {
        timerActive = false;
    }
    
    public virtual void ResumeTimer()
    {
        if (!hasExpired)
        {
            timerActive = true;
        }
    }
    
    public virtual void AddTime(float seconds)
    {
        timeRemaining += seconds;
        timeRemaining = Mathf.Min(timeRemaining, timerDuration);
        
        if (timerRing != null)
        {
            timerRing.UpdateTimer(timeRemaining);
        }
    }
    
    public float GetTimeRemaining()
    {
        return timeRemaining;
    }
    
    public float GetTimeRemainingPercent()
    {
        return hasTimer ? (timeRemaining / timerDuration) : 1f;
    }
    
    // ========== PROTECTED EVENT METHODS ==========
    
    protected virtual void OnSpawn()
    {
        PlaySound(spawnSound);
        SpawnVFX(spawnVFX);
        onMarkerSpawned?.Invoke();
        
        Debug.Log($"Marker spawned: {displayName} (ID: {markerID})");
    }
    
    protected virtual void OnMarkerClick()
    {
        hasBeenClicked = true;
        
        PlaySound(clickSound);
        SpawnVFX(clickVFX);
        onMarkerClicked?.Invoke();
        
        Debug.Log($"Marker clicked: {displayName}");
        
        // Abstract method - implemented by child classes
        HandleMarkerClick();
    }
    
    protected virtual void OnTimerWarning()
    {
        // Only trigger once
        if (timeRemaining > warningThreshold * timerDuration - 1f) return;
        
        PlaySound(warningSound);
        onTimerWarning?.Invoke();
        
        Debug.Log($"Timer warning for {displayName}: {timeRemaining:F0} seconds remaining");
    }
    
    protected virtual void OnTimerExpire()
    {
        if (hasExpired) return;
        
        hasExpired = true;
        timerActive = false;
        
        PlaySound(expireSound);
        SpawnVFX(expireVFX);
        onTimerExpired?.Invoke();
        
        Debug.Log($"Timer expired for {displayName}");
        
        // Abstract method - implemented by child classes
        HandleTimerExpiry();
    }
    
    protected virtual void OnMarkerDestroy()
    {
        onMarkerDestroyed?.Invoke();
        Debug.Log($"Marker destroyed: {displayName}");
    }
    
    // ========== ABSTRACT METHODS (must be implemented by child classes) ==========
    
    /// <summary>
    /// Called when marker is clicked. Implement specific behavior in child classes.
    /// </summary>
    protected abstract void HandleMarkerClick();
    
    /// <summary>
    /// Called when timer expires. Implement specific behavior in child classes.
    /// </summary>
    protected abstract void HandleTimerExpiry();
    
    // ========== HELPER METHODS ==========
    
    protected bool IsPlayerInRange()
    {
        if (playerTransform == null) return true; // Can't check, allow interaction
        
        float distance = Vector3.Distance(transform.position, playerTransform.position);
        return distance <= interactionRange;
    }
    
    protected bool IsDialogueActive()
    {
        // Check if Dialogue System conversation is active
        return PixelCrushers.DialogueSystem.DialogueManager.isConversationActive;
    }
    
    protected void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }
    
    protected void SpawnVFX(GameObject vfxPrefab)
    {
        if (vfxPrefab != null)
        {
            GameObject vfx = Instantiate(vfxPrefab, transform.position, Quaternion.identity);
            Destroy(vfx, 3f); // Auto-cleanup after 3 seconds
        }
    }
    
    public virtual void RemoveMarker()
    {
        OnMarkerDestroy();
        Destroy(gameObject);
    }
    
    // ========== DEBUG ==========
    
    protected virtual void OnDrawGizmosSelected()
    {
        if (requirePlayerProximity)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, interactionRange);
        }
    }
}