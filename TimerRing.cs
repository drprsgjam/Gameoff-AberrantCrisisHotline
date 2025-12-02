using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Visual timer component that displays a circular progress ring around markers
/// Uses two-sprite layering: background + fill for radial countdown effect
/// </summary>
public class TimerRing : MonoBehaviour
{
    [Header("=== DISPLAY TYPE ===")]
    [Tooltip("Use UI Image (canvas-based) or SpriteRenderer (world-space)")]
    public TimerDisplayType displayType = TimerDisplayType.UIImage;
    
    [Header("=== UI IMAGE SETUP (Recommended) ===")]
    [Tooltip("Background ring - always visible (dark/gray)")]
    public Image backgroundImage;
    
    [Tooltip("Fill ring - depletes over time (colored)")]
    public Image fillImage;
    
    [Tooltip("Background color (what shows when timer depletes)")]
    public Color backgroundColor = new Color(0.3f, 0.3f, 0.3f, 0.8f); // Dark gray
    
    [Header("=== SPRITE RENDERER SETUP (Advanced) ===")]
    [Tooltip("Background ring sprite renderer")]
    public SpriteRenderer backgroundRenderer;
    
    [Tooltip("Fill ring sprite renderer (put on top with higher sorting order)")]
    public SpriteRenderer fillRenderer;
    
    [Header("=== VISUAL SETTINGS ===")]
    [Tooltip("Color gradient over time (green -> yellow -> red)")]
    public Gradient colorGradient;
    
    [Tooltip("Rotate ring over time")]
    public bool rotateRing = false;
    
    [Tooltip("Rotation speed in degrees per second")]
    public float rotationSpeed = 30f;
    
    [Tooltip("Pulse the fill ring when in warning/critical zone")]
    public bool pulseWhenLow = true;
    
    [Tooltip("Pulse speed multiplier")]
    public float pulseSpeed = 3f;
    
    [Header("=== TEXT DISPLAY (Optional) ===")]
    [Tooltip("Show countdown text")]
    public bool showTimerText = false;
    
    [Tooltip("TextMeshPro text component for countdown")]
    public TMPro.TextMeshProUGUI timerText;
    
    [Tooltip("Text format: {0} = minutes, {1} = seconds")]
    public string textFormat = "{0}:{1:00}";
    
    private float maxDuration;
    private float currentTime;
    private float fillPercent = 1f;
    
    void Awake()
    {
        // Setup default gradient if none assigned
        if (colorGradient == null || colorGradient.colorKeys.Length == 0)
        {
            SetupDefaultGradient();
        }
        
        // Setup UI Image type
        if (displayType == TimerDisplayType.UIImage)
        {
            SetupUIImages();
        }
        // Setup SpriteRenderer type
        else if (displayType == TimerDisplayType.SpriteRenderer)
        {
            SetupSpriteRenderers();
        }
        
        // Hide text if not used
        if (timerText != null && !showTimerText)
        {
            timerText.gameObject.SetActive(false);
        }
    }
    
    void SetupUIImages()
    {
        // Configure background image
        if (backgroundImage != null)
        {
            backgroundImage.type = Image.Type.Simple;
            backgroundImage.color = backgroundColor;
        }
        
        // Configure fill image for radial depletion
        if (fillImage != null)
        {
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Radial360;
            fillImage.fillOrigin = (int)Image.Origin360.Top;
            fillImage.fillClockwise = false; // Empties counter-clockwise from top
            fillImage.fillAmount = 1f;
        }
    }
    
    void SetupSpriteRenderers()
    {
        // Set background color
        if (backgroundRenderer != null)
        {
            backgroundRenderer.color = backgroundColor;
        }
        
        // Fill renderer starts visible
        if (fillRenderer != null)
        {
            // For sprite renderers, we'll use a mask or scale approach
            // This is less ideal than UI Image but works for world-space
        }
    }
    
    public void Initialize(float duration)
    {
        maxDuration = duration;
        currentTime = duration;
        fillPercent = 1f;
        UpdateVisuals(1f); // Start at 100%
    }
    
    public void UpdateTimer(float timeRemaining)
    {
        currentTime = timeRemaining;
        fillPercent = Mathf.Clamp01(currentTime / maxDuration);
        
        UpdateVisuals(fillPercent);
        
        if (showTimerText && timerText != null)
        {
            UpdateTimerText(timeRemaining);
        }
    }
    
    void Update()
    {
        // Rotate entire ring
        if (rotateRing)
        {
            transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
        }
        
        // Pulse effect when low on time
        if (pulseWhenLow && fillPercent < 0.25f)
        {
            UpdatePulse();
        }
    }
    
    void UpdateVisuals(float percent)
    {
        Color currentColor = colorGradient.Evaluate(1f - percent); // Invert so 0% = red
        
        switch (displayType)
        {
            case TimerDisplayType.UIImage:
                UpdateUIImageVisuals(percent, currentColor);
                break;
                
            case TimerDisplayType.SpriteRenderer:
                UpdateSpriteRendererVisuals(percent, currentColor);
                break;
        }
    }
    
    void UpdateUIImageVisuals(float percent, Color color)
    {
        if (fillImage != null)
        {
            // Update the radial fill amount (this creates the pie chart effect!)
            fillImage.fillAmount = percent;
            
            // Update the color based on time remaining
            fillImage.color = color;
        }
        
        // Background always stays the same
        // As fill depletes, background becomes visible underneath
    }
    
    void UpdateSpriteRendererVisuals(float percent, Color color)
    {
        if (fillRenderer != null)
        {
            fillRenderer.color = color;
            
            // For sprite renderers without shader, we can use a simple scale approach
            // This isn't perfect radial but works as a visual indicator
            float scale = Mathf.Lerp(0.1f, 1f, percent);
            fillRenderer.transform.localScale = Vector3.one * scale;
        }
        
        // Note: For true radial with SpriteRenderer, you'd need a custom shader
        // or use a Sprite Mask component with multiple sprites
    }
    
    void UpdatePulse()
    {
        if (fillImage != null)
        {
            // Pulse the scale slightly
            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * 0.05f;
            fillImage.transform.localScale = Vector3.one * pulse;
        }
        else if (fillRenderer != null)
        {
            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * 0.05f;
            fillRenderer.transform.localScale = Vector3.one * pulse;
        }
    }
    
    void UpdateTimerText(float timeRemaining)
    {
        int minutes = Mathf.FloorToInt(timeRemaining / 60f);
        int seconds = Mathf.FloorToInt(timeRemaining % 60f);
        
        timerText.text = string.Format(textFormat, minutes, seconds);
    }
    
    void SetupDefaultGradient()
    {
        colorGradient = new Gradient();
        
        GradientColorKey[] colorKeys = new GradientColorKey[3];
        colorKeys[0] = new GradientColorKey(Color.green, 0f);    // 100% time = green
        colorKeys[1] = new GradientColorKey(Color.yellow, 0.5f); // 50% time = yellow
        colorKeys[2] = new GradientColorKey(Color.red, 1f);      // 0% time = red
        
        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[2];
        alphaKeys[0] = new GradientAlphaKey(1f, 0f);
        alphaKeys[1] = new GradientAlphaKey(1f, 1f);
        
        colorGradient.SetKeys(colorKeys, alphaKeys);
    }
    
    /// <summary>
    /// Manually set fill percentage (useful for testing)
    /// </summary>
    public void SetFillPercent(float percent)
    {
        fillPercent = Mathf.Clamp01(percent);
        UpdateVisuals(fillPercent);
    }
    
    /// <summary>
    /// Get current fill percentage
    /// </summary>
    public float GetFillPercent()
    {
        return fillPercent;
    }
}

public enum TimerDisplayType
{
    UIImage,         // Use UI Image components (canvas-based) - RECOMMENDED
    SpriteRenderer   // Use SpriteRenderer (world-space) - requires shader for true radial
}