using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Events;

[System.Serializable]
public class MarkerData
{
    public string markerID;
    public string markerType; // "call" or "event"
    public string displayName;
    public float spawnTime; // Seconds from game start (or time of day if using time system)
    public float duration; // Timer duration in seconds
    public float posX;
    public float posY;
    public string priority; // "low", "medium", "high"
    public bool oneTimeOnly;
    
    // Optional fields
    public string description;
    public string requiredFlag; // Only spawn if this flag is true
}

[System.Serializable]
public class SerializableHashSet
{
    public List<string> items = new List<string>();
    
    public SerializableHashSet(HashSet<string> set)
    {
        items = set.ToList();
    }
}

public class MarkerSpawner : MonoBehaviour
{
    [Header("=== PREFAB REFERENCES ===")]
    [Tooltip("Prefab for call markers")]
    public GameObject callMarkerPrefab;
    
    [Tooltip("Prefab for event markers")]
    public GameObject eventMarkerPrefab;
    
    [Header("=== SPAWN LOCATION ===")]
    [Tooltip("Parent transform for markers (same GameObject as boundary, or separate container)")]
    public Transform markerParent;
    
    [Tooltip("MapBoundaryHelper component that defines map size")]
    public MapBoundaryHelper mapBoundary;
    
    [Tooltip("Use normalized coordinates (0-1) - recommended")]
    public bool useNormalizedCoordinates = true;
    
    [Header("=== DATA SOURCE ===")]
    [Tooltip("CSV file with marker data (place in Resources folder)")]
    public TextAsset markerDataCSV;
    
    [Tooltip("Or manually define markers in inspector")]
    public List<MarkerData> manualMarkerData = new List<MarkerData>();
    
    [Header("=== TIME SETTINGS ===")]
    [Tooltip("Use game time system instead of real-time sequence")]
    public bool useGameTime = false;
    
    [Tooltip("Reference to TimeManager (if using game time)")]
    public TimeManager timeManager;
    
    [Tooltip("Pause all timers and spawning when a marker is interacted with")]
    public bool pauseOnMarkerInteraction = true;
    
    [Header("=== SPAWN BEHAVIOR ===")]
    [Tooltip("Auto-start spawning on Start()")]
    public bool autoStart = true;
    
    [Tooltip("Sequential mode: spawn markers one at a time, next only after previous is completed")]
    public bool sequentialSpawning = false;
    
    [Tooltip("Maximum number of active markers at once (0 = unlimited) - ignored in sequential mode")]
    public int maxActiveMarkers = 5;

    [Tooltip("Automatically resume system when marker is completed")]
public bool autoResumeOnComplete = true;
    
    [Header("=== EVENTS ===")]
    public UnityEvent<string> onMarkerSpawned;
    public UnityEvent<string> onMarkerCompleted;
    public UnityEvent onSystemPaused;
    public UnityEvent onSystemResumed;
    
    // Private tracking
    private List<MarkerData> markerQueue = new List<MarkerData>();
    private HashSet<string> completedMarkers = new HashSet<string>();
    private List<GameObject> activeMarkers = new List<GameObject>();
    private float gameTime = 0f;
    private bool spawningActive = false;
    private bool isPaused = false;
    private int sequentialIndex = 0; // Track current position in sequential queue
    private bool waitingForCompletion = false; // True when waiting for current marker to finish
    
    // Singleton for easy access
    public static MarkerSpawner Instance { get; private set; }
    
    
    void Start()
{
    // Set singleton
    if (Instance == null)
    {
        Instance = this;
    }
    else
    {
        Debug.LogWarning("Multiple MarkerSpawner instances detected!");
    }
    
    // TEMPORARY FOR TESTING - DELETE AFTER
    PlayerPrefs.DeleteKey("CompletedMarkers");
    
    LoadCompletedMarkers();
    LoadMarkerData();
    
    if (autoStart)
    {
        StartSpawning();
    }
}
    void Update()
    {
        if (!spawningActive || isPaused) return;
        
        // Clean up destroyed markers
        activeMarkers.RemoveAll(m => m == null);
        
        // Update game time
        if (!useGameTime)
        {
            gameTime += Time.deltaTime;
        }
        
        // Check for markers to spawn
        CheckSpawnQueue();
    }
    
    // ========== DATA LOADING ==========
    
    void LoadMarkerData()
    {
        markerQueue.Clear();
        
        // Load from CSV if provided
        if (markerDataCSV != null)
        {
            LoadFromCSV();
        }
        // Otherwise use manual data
        else if (manualMarkerData.Count > 0)
        {
            markerQueue.AddRange(manualMarkerData);
        }
        else
        {
            Debug.LogWarning("MarkerSpawner: No marker data provided!");
        }
        
        // Sort by spawn time (only in time-based mode)
        if (!sequentialSpawning)
        {
            markerQueue = markerQueue.OrderBy(m => m.spawnTime).ToList();
        }
        
        Debug.Log($"Loaded {markerQueue.Count} markers into spawn queue");
    }
    
    void LoadFromCSV()
    {
        string[] lines = markerDataCSV.text.Split('\n');
        
        // Skip header row
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            
            string[] fields = lines[i].Split(',');
            
            if (fields.Length < 9)
            {
                Debug.LogWarning($"Invalid CSV row {i}: Not enough fields");
                continue;
            }
            
            MarkerData data = new MarkerData
            {
                markerID = fields[0].Trim(),
                markerType = fields[1].Trim(),
                displayName = fields[2].Trim(),
                spawnTime = ParseFloat(fields[3]),
                duration = ParseFloat(fields[4]),
                posX = ParseFloat(fields[5]),
                posY = ParseFloat(fields[6]),
                priority = fields[7].Trim(),
                oneTimeOnly = ParseBool(fields[8])
            };
            
            // Optional fields
            if (fields.Length > 9) data.description = fields[9].Trim();
            if (fields.Length > 10) data.requiredFlag = fields[10].Trim();
            
            markerQueue.Add(data);
        }
    }
    
    float ParseFloat(string value)
    {
        float result;
        if (float.TryParse(value.Trim(), out result))
            return result;
        return 0f;
    }
    
    bool ParseBool(string value)
    {
        value = value.Trim().ToLower();
        return value == "true" || value == "1" || value == "yes";
    }
    
    // ========== SPAWNING LOGIC ==========
    
    void CheckSpawnQueue()
    {
        // SEQUENTIAL MODE: Spawn one at a time
        if (sequentialSpawning)
        {
            // If waiting for current marker to complete, don't spawn
            if (waitingForCompletion)
            {
                return;
            }
            
            // If there are markers left in queue
            if (sequentialIndex < markerQueue.Count)
            {
                MarkerData data = markerQueue[sequentialIndex];
                
                Debug.Log($"[MarkerSpawner] Sequential spawn: {data.displayName} (index {sequentialIndex})");
                
                if (CanSpawnMarker(data))
                {
                    SpawnMarker(data);
                    waitingForCompletion = true; // Wait for this one to finish
                }
                
                sequentialIndex++; // Move to next marker (even if skipped)
            }
            else
            {
                Debug.Log("[MarkerSpawner] Sequential queue exhausted");
            }
            
            return;
        }
        
        // TIME-BASED MODE: Original behavior
        // Check if we hit max active markers
        if (maxActiveMarkers > 0 && activeMarkers.Count >= maxActiveMarkers)
        {
            return;
        }
        
        float currentTime = useGameTime && timeManager != null 
            ? timeManager.currentTime 
            : gameTime;
        
        // Spawn all markers whose time has come
        for (int i = markerQueue.Count - 1; i >= 0; i--)
        {
            MarkerData data = markerQueue[i];
            
            if (currentTime >= data.spawnTime)
            {
                Debug.Log($"[MarkerSpawner] Time to spawn: {data.displayName} (time: {currentTime:F1} >= {data.spawnTime:F1})");
                
                // Check if we should spawn this marker
                if (CanSpawnMarker(data))
                {
                    SpawnMarker(data);
                }
                else
                {
                    Debug.LogWarning($"[MarkerSpawner] Skipped marker: {data.displayName}");
                }
                
                // Remove from queue regardless
                markerQueue.RemoveAt(i);
                
                // Check max markers again
                if (maxActiveMarkers > 0 && activeMarkers.Count >= maxActiveMarkers)
                {
                    Debug.Log($"[MarkerSpawner] Hit max active markers limit ({maxActiveMarkers})");
                    break;
                }
            }
        }
    }
    
    bool CanSpawnMarker(MarkerData data)
    {
        // Check if already completed
        if (data.oneTimeOnly && completedMarkers.Contains(data.markerID))
        {
            Debug.Log($"Skipping marker '{data.markerID}' - already completed");
            return false;
        }
        
        // Check required flag (if using Adventure Creator variables)
        if (!string.IsNullOrEmpty(data.requiredFlag))
        {
            // Example: Check AC variable
            try
            {
                int flagID = AC.GlobalVariables.GetVariable(data.requiredFlag).id;
                bool flagValue = AC.GlobalVariables.GetBooleanValue(flagID);
                if (!flagValue)
                {
                    Debug.Log($"Skipping marker '{data.markerID}' - required flag '{data.requiredFlag}' is false");
                    return false;
                }
            }
            catch
            {
                Debug.LogWarning($"Could not find required flag '{data.requiredFlag}'");
            }
        }
        
        return true;
    }
    
    void SpawnMarker(MarkerData data)
    {
        // Choose correct prefab
        GameObject prefab = null;
        
        if (data.markerType.ToLower() == "call")
        {
            prefab = callMarkerPrefab;
        }
        else if (data.markerType.ToLower() == "event")
        {
            prefab = eventMarkerPrefab;
        }
        else
        {
            Debug.LogError($"Unknown marker type: {data.markerType}");
            return;
        }
        
        if (prefab == null)
        {
            Debug.LogError($"No prefab assigned for marker type: {data.markerType}");
            return;
        }
        
        // Instantiate marker as child of marker parent
        GameObject markerObj = Instantiate(prefab, markerParent);
        
        // Get BaseMarker component
        BaseMarker baseMarker = markerObj.GetComponent<BaseMarker>();
        
        if (baseMarker != null)
        {
            // 1. INJECT DATA (This happens safely now because Start() is empty)
            baseMarker.markerID = data.markerID;
            baseMarker.displayName = data.displayName;
            baseMarker.hasTimer = true;
            baseMarker.timerDuration = data.duration;
            baseMarker.oneTimeClick = data.oneTimeOnly;
            
            // 2. HANDLE POSITION
            Vector3 targetPosition;
            if (useNormalizedCoordinates && mapBoundary != null)
            {
                Vector2 normalized = new Vector2(data.posX, data.posY);
                targetPosition = mapBoundary.NormalizedToWorld(normalized);
                targetPosition = markerParent.InverseTransformPoint(targetPosition);
                
                Debug.Log($"✓ Spawned '{data.displayName}' at normalized ({data.posX:F2}, {data.posY:F2})");
            }
            else
            {
                targetPosition = new Vector3(data.posX, data.posY, 0);
                Debug.Log($"✓ Spawned '{data.displayName}' at local ({data.posX}, {data.posY})");
            }
            markerObj.transform.localPosition = targetPosition;

            // 3. ADD TRACKER
            MarkerDestructionTracker tracker = markerObj.AddComponent<MarkerDestructionTracker>();
            tracker.markerID = data.markerID;
            tracker.spawner = this;

            // 4. *** CRITICAL STEP *** 
            // Now that ID and Data are set, we tell the marker to "Start" logic
            baseMarker.InitializeMarker();
            
            Debug.Log($"[MarkerSpawner] Initialized {data.markerID}");
        }
        else
        {
            Debug.LogError($"[MarkerSpawner] No BaseMarker component found on prefab!");
            Destroy(markerObj);
            return;
        }
        
        // Track active marker
        activeMarkers.Add(markerObj);
        
        Debug.Log($"✓ Spawned marker: {data.displayName} ({data.markerType}) at ({data.posX}, {data.posY})");
        
        // Invoke event
        onMarkerSpawned?.Invoke(data.markerID);
    }
    
    public void OnMarkerRemoved(string markerID)
{
    // Mark as completed
    if (!completedMarkers.Contains(markerID))
    {
        completedMarkers.Add(markerID);
        SaveCompletedMarkers();
        onMarkerCompleted?.Invoke(markerID);
    }
    
    // In sequential mode, allow next marker to spawn
    if (sequentialSpawning)
    {
        waitingForCompletion = false;
        Debug.Log("[MarkerSpawner] Sequential marker completed, ready for next");
    }
    
    // Auto-resume if enabled
    if (autoResumeOnComplete)
    {
        ResumeSystem();
    }
}
    
    // ========== SAVE/LOAD COMPLETED MARKERS ==========
    
    void SaveCompletedMarkers()
    {
        string json = JsonUtility.ToJson(new SerializableHashSet(completedMarkers));
        PlayerPrefs.SetString("CompletedMarkers", json);
        PlayerPrefs.Save();
        
        Debug.Log($"Saved {completedMarkers.Count} completed markers");
    }
    
    void LoadCompletedMarkers()
    {
        string json = PlayerPrefs.GetString("CompletedMarkers", "");
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                var data = JsonUtility.FromJson<SerializableHashSet>(json);
                completedMarkers = new HashSet<string>(data.items);
                Debug.Log($"Loaded {completedMarkers.Count} completed markers");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Error loading completed markers: {e.Message}");
            }
        }
    }
    
    // ========== PUBLIC API ==========
    
    /// <summary>
    /// Start spawning markers
    /// </summary>
    public void StartSpawning()
    {
        spawningActive = true;
        gameTime = 0f;
        sequentialIndex = 0;
        waitingForCompletion = false;
        Debug.Log("Marker spawning started" + (sequentialSpawning ? " (SEQUENTIAL MODE)" : " (TIME-BASED MODE)"));
    }
    
    /// <summary>
    /// Stop spawning markers
    /// </summary>
    public void StopSpawning()
    {
        spawningActive = false;
        Debug.Log("Marker spawning stopped");
    }
    
    /// <summary>
    /// Reset all completed markers (for testing)
    /// </summary>
    public void ResetCompletedMarkers()
    {
        completedMarkers.Clear();
        PlayerPrefs.DeleteKey("CompletedMarkers");
        Debug.Log("Reset all completed markers");
    }
    
    /// <summary>
    /// Manually spawn a specific marker by ID
    /// </summary>
    public void SpawnMarkerByID(string markerID)
    {
        MarkerData data = markerQueue.FirstOrDefault(m => m.markerID == markerID);
        
        if (data != null)
        {
            if (CanSpawnMarker(data))
            {
                SpawnMarker(data);
                markerQueue.Remove(data);
            }
        }
        else
        {
            Debug.LogWarning($"Marker '{markerID}' not found in queue");
        }
    }
    
    /// <summary>
    /// Check if a marker has been completed
    /// </summary>
    public bool IsMarkerCompleted(string markerID)
    {
        return completedMarkers.Contains(markerID);
    }
    
    /// <summary>
    /// Get number of markers remaining in queue
    /// </summary>
    public int GetQueueCount()
    {
        return markerQueue.Count;
    }
    
    /// <summary>
    /// Get number of currently active markers
    /// </summary>
    public int GetActiveCount()
    {
        activeMarkers.RemoveAll(m => m == null);
        return activeMarkers.Count;
    }
    
    /// <summary>
    /// Pause all timers and spawning (called by markers when clicked)
    /// </summary>
    public void PauseSystem()
    {
        if (!pauseOnMarkerInteraction || isPaused) return;
        
        isPaused = true;
        
        // Pause TimeManager if using game time
        if (useGameTime && timeManager != null)
        {
            timeManager.isPaused = true;
        }
        
        // Notify all active markers to pause
        foreach (GameObject markerObj in activeMarkers)
        {
            if (markerObj != null)
            {
                BaseMarker marker = markerObj.GetComponent<BaseMarker>();
                if (marker != null && marker.hasTimer)
                {
                    marker.PauseTimer();
                }
            }
        }
        
        onSystemPaused?.Invoke();
        Debug.Log("[MarkerSpawner] System PAUSED");
    }
    
    /// <summary>
    /// Resume all timers and spawning (called when window closes)
    /// </summary>
    public void ResumeSystem()
    {
        if (!isPaused) return;
        
        isPaused = false;
        
        // Resume TimeManager if using game time
        if (useGameTime && timeManager != null)
        {
            timeManager.isPaused = false;
        }
        
        // Notify all active markers to resume
        foreach (GameObject markerObj in activeMarkers)
        {
            if (markerObj != null)
            {
                BaseMarker marker = markerObj.GetComponent<BaseMarker>();
                if (marker != null && marker.hasTimer)
                {
                    marker.ResumeTimer();
                }
            }
        }
        
        onSystemResumed?.Invoke();
        Debug.Log("[MarkerSpawner] System RESUMED");
    }
    
    /// <summary>
    /// Check if system is currently paused
    /// </summary>
    public bool IsPaused()
    {
        return isPaused;
    }
    
    /// <summary>
    /// Force spawn next marker in sequential mode (skips waiting)
    /// </summary>
    public void ForceNextSequential()
    {
        if (sequentialSpawning)
        {
            waitingForCompletion = false;
            Debug.Log("[MarkerSpawner] Forced next sequential marker");
        }
        else
        {
            Debug.LogWarning("ForceNextSequential() only works in sequential mode");
        }
    }
    
    /// <summary>
    /// Get current sequential progress (for UI display)
    /// </summary>
    public string GetSequentialProgress()
    {
        if (sequentialSpawning)
        {
            return $"{sequentialIndex}/{markerQueue.Count}";
        }
        return "N/A (not in sequential mode)";
    }
    
    // ========== DEBUG ==========
    
    void OnDrawGizmos()
    {
        // Draw marker parent location
        if (markerParent != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(markerParent.position, 0.3f);
            
#if UNITY_EDITOR
            UnityEditor.Handles.Label(markerParent.position + Vector3.up * 0.5f, "Markers Spawn Here");
#endif
        }
    }
}

// ========== OPTIONAL TIME MANAGER ==========

public class TimeManager : MonoBehaviour
{
    public static TimeManager instance;
    
    [Header("Time Settings")]
    public float currentTime = 9.0f; // Hours (9.0 = 9:00 AM)
    public float timeScale = 60f; // 1 real second = 1 game minute
    public bool isPaused = false;
    
    void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);
    }
    
    void Update()
    {
        if (!isPaused)
        {
            // Advance time
            currentTime += (Time.deltaTime * timeScale) / 3600f;
            
            // Wrap to 24-hour format
            if (currentTime >= 24f)
            {
                currentTime -= 24f;
            }
        }
    }
    
    public string GetTimeString()
    {
        int hours = Mathf.FloorToInt(currentTime);
        int minutes = Mathf.FloorToInt((currentTime - hours) * 60);
        return $"{hours:00}:{minutes:00}";
    }
}

// ========== HELPER COMPONENT ==========

/// <summary>
/// Tracks when a marker GameObject is destroyed and notifies the spawner
/// </summary>
public class MarkerDestructionTracker : MonoBehaviour
{
    public string markerID;
    public MarkerSpawner spawner;
    
    void OnDestroy()
    {
        if (spawner != null)
        {
            spawner.OnMarkerRemoved(markerID);
        }
    }
}