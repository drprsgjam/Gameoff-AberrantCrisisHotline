using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Attached to each button prefab instance.
/// Stores the item data and triggers the UI update when clicked.
/// </summary>
public class ItemButton : MonoBehaviour
{
    [Header("Button References")]
    public TextMeshProUGUI buttonTitleText;
    
    // Hidden references
    private ItemData itemData;
    private DatabaseUIManager uiManager;
    
    /// <summary>
    /// Initialize the button with data and reference to UI manager
    /// </summary>
    public void Initialize(ItemData data, DatabaseUIManager manager)
    {
        itemData = data;
        uiManager = manager;
        
        // Set button title
        if (buttonTitleText != null)
        {
            buttonTitleText.text = data.title;
        }
        
        // Add click listener
        GetComponent<Button>().onClick.AddListener(OnButtonClicked);
    }
    
    /// <summary>
    /// Called when this button is clicked
    /// </summary>
    private void OnButtonClicked()
    {
        if (uiManager != null)
        {
            uiManager.DisplayItemDetails(itemData);
        }
    }
}