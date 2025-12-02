using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Helper component for the invisible sprite that defines map boundaries.
/// Shows mouse position in normalized coordinates when hovering in Scene view.
/// </summary>
public class MapBoundaryHelper : MonoBehaviour
{
    [Header("Boundary Settings")]
    [Tooltip("The sprite renderer that defines the map size (can be disabled)")]
    public SpriteRenderer boundarySprite;
    
    [Header("Gizmo Display")]
    [Tooltip("Show boundary box in Scene view")]
    public bool showBoundaryGizmo = true;
    
    [Tooltip("Show corner markers")]
    public bool showCornerMarkers = true;
    
    [Tooltip("Show grid lines")]
    public bool showGrid = true;
    
    [Tooltip("Number of grid divisions (e.g., 4 = quarters)")]
    public int gridDivisions = 4;
    
    [Header("Mouse Position Display")]
    [Tooltip("Show mouse position when hovering in Scene view")]
    public bool showMousePosition = true;
    
    [Tooltip("Update in real-time (can be slow in large scenes)")]
    public bool realtimeMouseTracking = true;
    
    private Vector3 lastMousePosition;
    private bool mouseInBounds = false;
    
    void Start()
    {
        // Auto-find sprite renderer if not assigned
        if (boundarySprite == null)
        {
            boundarySprite = GetComponent<SpriteRenderer>();
        }
        
        if (boundarySprite == null)
        {
            Debug.LogWarning("MapBoundaryHelper: No SpriteRenderer found! Assign one in the inspector.");
        }
    }
    
    public Bounds GetBounds()
    {
        if (boundarySprite != null && boundarySprite.sprite != null)
        {
            return boundarySprite.bounds;
        }
        
        // Fallback to transform scale
        return new Bounds(transform.position, transform.localScale);
    }
    
    /// <summary>
    /// Convert world position to normalized coordinates (0-1)
    /// </summary>
    public Vector2 WorldToNormalized(Vector3 worldPos)
    {
        Bounds bounds = GetBounds();
        
        float normX = (worldPos.x - bounds.min.x) / bounds.size.x;
        float normY = (worldPos.y - bounds.min.y) / bounds.size.y;
        
        return new Vector2(normX, normY);
    }
    
    /// <summary>
    /// Convert normalized coordinates (0-1) to world position
    /// </summary>
    public Vector3 NormalizedToWorld(Vector2 normalized)
    {
        Bounds bounds = GetBounds();
        
        float worldX = bounds.min.x + (normalized.x * bounds.size.x);
        float worldY = bounds.min.y + (normalized.y * bounds.size.y);
        
        return new Vector3(worldX, worldY, transform.position.z);
    }
    
    /// <summary>
    /// Check if a world position is within bounds
    /// </summary>
    public bool IsInBounds(Vector3 worldPos)
    {
        Bounds bounds = GetBounds();
        return bounds.Contains(worldPos);
    }
    
#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (boundarySprite == null) return;
        
        Bounds bounds = GetBounds();
        
        // Draw boundary box
        if (showBoundaryGizmo)
        {
            Gizmos.color = new Color(0, 1, 0, 0.5f);
            Gizmos.DrawWireCube(bounds.center, bounds.size);
            
            // Draw filled semi-transparent box
            Gizmos.color = new Color(0, 1, 0, 0.1f);
            Gizmos.DrawCube(bounds.center, bounds.size);
        }
        
        // Draw corner markers
        if (showCornerMarkers)
        {
            Gizmos.color = Color.yellow;
            float markerSize = 0.2f;
            
            // Bottom-left (0,0)
            Gizmos.DrawWireSphere(bounds.min, markerSize);
            Handles.Label(bounds.min + Vector3.down * 0.5f, "(0.0, 0.0)", EditorStyles.boldLabel);
            
            // Bottom-right (1,0)
            Vector3 bottomRight = new Vector3(bounds.max.x, bounds.min.y, bounds.center.z);
            Gizmos.DrawWireSphere(bottomRight, markerSize);
            Handles.Label(bottomRight + Vector3.down * 0.5f, "(1.0, 0.0)", EditorStyles.boldLabel);
            
            // Top-left (0,1)
            Vector3 topLeft = new Vector3(bounds.min.x, bounds.max.y, bounds.center.z);
            Gizmos.DrawWireSphere(topLeft, markerSize);
            Handles.Label(topLeft + Vector3.up * 0.5f, "(0.0, 1.0)", EditorStyles.boldLabel);
            
            // Top-right (1,1)
            Gizmos.DrawWireSphere(bounds.max, markerSize);
            Handles.Label(bounds.max + Vector3.up * 0.5f, "(1.0, 1.0)", EditorStyles.boldLabel);
            
            // Center (0.5, 0.5)
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(bounds.center, markerSize);
            Handles.Label(bounds.center, "(0.5, 0.5) CENTER", EditorStyles.boldLabel);
        }
        
        // Draw grid
        if (showGrid && gridDivisions > 0)
        {
            Gizmos.color = new Color(0, 1, 0, 0.3f);
            
            // Vertical lines
            for (int i = 1; i < gridDivisions; i++)
            {
                float t = (float)i / gridDivisions;
                float x = bounds.min.x + (t * bounds.size.x);
                Vector3 start = new Vector3(x, bounds.min.y, bounds.center.z);
                Vector3 end = new Vector3(x, bounds.max.y, bounds.center.z);
                Gizmos.DrawLine(start, end);
                
                // Label
                Handles.Label(new Vector3(x, bounds.max.y + 0.3f, bounds.center.z), 
                    $"{t:F2}", EditorStyles.miniLabel);
            }
            
            // Horizontal lines
            for (int i = 1; i < gridDivisions; i++)
            {
                float t = (float)i / gridDivisions;
                float y = bounds.min.y + (t * bounds.size.y);
                Vector3 start = new Vector3(bounds.min.x, y, bounds.center.z);
                Vector3 end = new Vector3(bounds.max.x, y, bounds.center.z);
                Gizmos.DrawLine(start, end);
                
                // Label
                Handles.Label(new Vector3(bounds.min.x - 0.5f, y, bounds.center.z), 
                    $"{t:F2}", EditorStyles.miniLabel);
            }
        }
        
        // Draw mouse position if hovering
        if (showMousePosition && mouseInBounds)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(lastMousePosition, 0.3f);
            
            Vector2 normalized = WorldToNormalized(lastMousePosition);
            
            // Draw crosshair
            Gizmos.DrawLine(lastMousePosition + Vector3.left * 0.5f, lastMousePosition + Vector3.right * 0.5f);
            Gizmos.DrawLine(lastMousePosition + Vector3.down * 0.5f, lastMousePosition + Vector3.up * 0.5f);
            
            // Display normalized coordinates
            GUIStyle style = new GUIStyle(EditorStyles.boldLabel);
            style.normal.textColor = Color.red;
            style.fontSize = 14;
            
            Handles.Label(lastMousePosition + Vector3.up * 0.7f, 
                $"Normalized: ({normalized.x:F3}, {normalized.y:F3})\nWorld: ({lastMousePosition.x:F2}, {lastMousePosition.y:F2})", 
                style);
        }
    }
    
    void OnDrawGizmosSelected()
    {
        // Additional info when selected
        Bounds bounds = GetBounds();
        
        GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel);
        titleStyle.normal.textColor = Color.white;
        titleStyle.fontSize = 16;
        
        Handles.Label(bounds.center + Vector3.down * (bounds.size.y / 2 + 1f), 
            $"MAP BOUNDARY\nSize: {bounds.size.x:F2} × {bounds.size.y:F2}", 
            titleStyle);
    }
    
    // Update mouse position when Scene view is active
    void OnValidate()
    {
#if UNITY_EDITOR
        if (realtimeMouseTracking)
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            SceneView.duringSceneGui += OnSceneGUI;
        }
        else
        {
            SceneView.duringSceneGui -= OnSceneGUI;
        }
#endif
    }
    
    void OnEnable()
    {
#if UNITY_EDITOR
        if (realtimeMouseTracking)
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            SceneView.duringSceneGui += OnSceneGUI;
        }
#endif
    }
    
    void OnDisable()
    {
#if UNITY_EDITOR
        SceneView.duringSceneGui -= OnSceneGUI;
#endif
    }
    
    void OnDestroy()
    {
#if UNITY_EDITOR
        SceneView.duringSceneGui -= OnSceneGUI;
#endif
    }
    
    void OnSceneGUI(SceneView sceneView)
    {
        // Safety check - if this object is destroyed, unsubscribe
        if (this == null || !this)
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            return;
        }
        
        if (!showMousePosition || boundarySprite == null) return;
        
        // Get mouse position in scene view
        Event e = Event.current;
        
        if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag)
        {
            // Convert mouse position to world position
            Vector3 mousePos = e.mousePosition;
            mousePos.y = sceneView.camera.pixelHeight - mousePos.y; // Flip Y
            
            Ray ray = sceneView.camera.ScreenPointToRay(mousePos);
            Plane plane = new Plane(Vector3.forward, transform.position);
            
            if (plane.Raycast(ray, out float distance))
            {
                Vector3 worldPos = ray.GetPoint(distance);
                lastMousePosition = worldPos;
                mouseInBounds = IsInBounds(worldPos);
                
                sceneView.Repaint();
            }
        }
    }
#endif
    
    // ========== PUBLIC API ==========
    
    /// <summary>
    /// Print current normalized coordinates to console (for testing)
    /// </summary>
    [ContextMenu("Print Current Mouse Position")]
    public void PrintMousePosition()
    {
        if (mouseInBounds)
        {
            Vector2 normalized = WorldToNormalized(lastMousePosition);
            Debug.Log($"Mouse Position:\n" +
                     $"  Normalized: ({normalized.x:F3}, {normalized.y:F3})\n" +
                     $"  World: ({lastMousePosition.x:F2}, {lastMousePosition.y:F2})\n" +
                     $"  Copy to CSV: {normalized.x:F3},{normalized.y:F3}");
        }
        else
        {
            Debug.Log("Mouse is not within map bounds");
        }
    }
}
