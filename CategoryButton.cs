using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Attached to each dynamically spawned category button.
/// Handles the visual state and communicates with DatabaseUIManager.
/// </summary>
public class CategoryButton : MonoBehaviour
{
    [Header("Button References")]
    public TextMeshProUGUI buttonText;
    public Image buttonBackground;
    
    // Internal data
    private string categoryName;
    private DatabaseUIManager uiManager;
    private Button button;
    
    /// <summary>
    /// Initialize the category button with data
    /// </summary>
    public void Initialize(string category, DatabaseUIManager manager, Color inactiveColor)
    {
        categoryName = category;
        uiManager = manager;
        
        // Get or add button component
        button = GetComponent<Button>();
        if (button == null)
        {
            button = gameObject.AddComponent<Button>();
        }
        
        // Setup button text
        if (buttonText != null)
        {
            buttonText.text = categoryName.ToUpper(); // Display as uppercase
        }
        
        // Setup button background
        if (buttonBackground == null)
        {
            buttonBackground = GetComponent<Image>();
        }
        
        // Set initial color
        if (buttonBackground != null)
        {
            buttonBackground.color = inactiveColor;
        }
        
        // Add click listener
        button.onClick.AddListener(OnButtonClicked);
        
        Debug.Log($"Initialized category button: {categoryName}");
    }
    
    /// <summary>
    /// Called when this category button is clicked
    /// </summary>
    private void OnButtonClicked()
    {
        if (uiManager != null)
        {
            uiManager.OnCategoryButtonClicked(categoryName);
        }
    }
    
    /// <summary>
    /// Set the visual state of this button (active/inactive)
    /// </summary>
    public void SetActive(bool active, Color activeColor, Color inactiveColor)
    {
        if (buttonBackground != null)
        {
            buttonBackground.color = active ? activeColor : inactiveColor;
        }
    }
    
    /// <summary>
    /// Get the category name this button represents
    /// </summary>
    public string GetCategoryName()
    {
        return categoryName;
    }
}