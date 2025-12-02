using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using PixelCrushers.DialogueSystem;


/// <summary>
/// Main controller with dynamic category buttons and subcategory filtering.
/// </summary>
public class DatabaseUIManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The Content object inside the Scroll View where item buttons will spawn")]
    public Transform scrollViewContent;
    
    [Tooltip("The item button prefab to instantiate")]
    public GameObject buttonPrefab;
    
    [Header("Database Canvas")]
    [Tooltip("The Canvas component of the glossary/database UI that will be shown/hidden")]
    public Canvas databaseCanvas;
    
    [Header("Navigation Lock (for Selection Mode)")]
    [Tooltip("Navigation buttons to disable during selection (Mission, Inventory, etc.)")]
    public Button[] navigationButtons;
    
    [Tooltip("Alternative: Canvas containing navigation buttons to disable via Graphics Raycaster")]
    public Canvas navigationButtonCanvas;
    
    [Header("Display Panel")]
    [Tooltip("Display elements that update when a button is clicked")]
    public TextMeshProUGUI displayTitle;
    public TextMeshProUGUI displayDescription;
    public Image displayImage;
    
    [Header("Dialogue System Integration")]
    [Tooltip("The 'Select This Entry' button that sends message to Dialogue System")]
    public Button selectEntryButton;
    
    [Header("Category Filter UI")]
    [Tooltip("Panel where category buttons will be spawned")]
    public Transform categoryButtonPanel;
    
    [Tooltip("Prefab for category buttons")]
    public GameObject categoryButtonPrefab;
    
    [Tooltip("Dropdown for selecting subcategory")]
    public TMP_Dropdown subcategoryDropdown;
    
    [Header("Category Button Colors")]
    [Tooltip("Color for the active/selected category button")]
    public Color activeCategoryColor = new Color(1f, 0.92f, 0.016f); // Yellow/Gold
    
    [Tooltip("Color for inactive category buttons")]
    public Color inactiveCategoryColor = new Color(0f, 0.8f, 0.8f); // Cyan/Teal
    
    [Header("Optional: Text Animator Support")]
    [Tooltip("Check this if you're using Text Animator on the display text")]
    public bool useTextAnimator = false;
    
    // Internal references
    private CSVReader csvReader;
    private List<ItemData> allItems;
    private List<ItemData> filteredItems;
    private ItemData currentlyDisplayedItem;
    
    // Category tracking
    private string currentCategory = "";
    private string currentSubcategory = "All";
    private List<CategoryButton> categoryButtons = new List<CategoryButton>();
    
    // Track navigation lock state
    private GraphicRaycaster navigationRaycaster;
    
    void Start()
    {
        // Get or add CSV reader component
        csvReader = GetComponent<CSVReader>();
        if (csvReader == null)
        {
            csvReader = gameObject.AddComponent<CSVReader>();
        }
        
        // Setup the select entry button
        if (selectEntryButton != null)
        {
            selectEntryButton.onClick.AddListener(OnSelectEntryClicked);
            //selectEntryButton.gameObject.SetActive(false);
        }
        
        // Setup subcategory dropdown
        if (subcategoryDropdown != null)
        {
            subcategoryDropdown.onValueChanged.AddListener(OnSubcategoryChanged);
        }
        
        // Cache the Graphics Raycaster if using canvas approach
        if (navigationButtonCanvas != null)
        {
            navigationRaycaster = navigationButtonCanvas.GetComponent<GraphicRaycaster>();
        }
        
        
        // Load data and populate UI
        LoadAndPopulateUI();
        
        // Start with database hidden
    
    }
    
    /// <summary>
    /// Loads data from CSV and creates all UI elements
    /// </summary>
    private void LoadAndPopulateUI()
    {
        // Load items from CSV
        allItems = csvReader.LoadItemsFromCSV();
        
        if (allItems == null || allItems.Count == 0)
        {
            Debug.LogError("No items loaded from CSV!");
            return;
        }
        
        // Create category buttons
        CreateCategoryButtons();
        
        // Set first category as active if available
        if (categoryButtons.Count > 0)
        {
            OnCategoryButtonClicked(categoryButtons[0].GetCategoryName());
        }
    }
    
    /// <summary>
    /// Creates dynamic category buttons based on CSV data
    /// </summary>
    private void CreateCategoryButtons()
    {
        if (categoryButtonPanel == null || categoryButtonPrefab == null)
        {
            Debug.LogError("Category button panel or prefab not assigned!");
            return;
        }
        
        // Clear any existing buttons
        foreach (Transform child in categoryButtonPanel)
        {
            Destroy(child.gameObject);
        }
        categoryButtons.Clear();
        
        // Get unique categories from CSV
        List<string> categories = csvReader.GetUniqueCategories(allItems);
        
        // Create a button for each category
        foreach (string category in categories)
        {
            GameObject buttonObj = Instantiate(categoryButtonPrefab, categoryButtonPanel);
            buttonObj.name = $"CategoryButton_{category}";
            
            // Get or add CategoryButton component
            CategoryButton catButton = buttonObj.GetComponent<CategoryButton>();
            if (catButton == null)
            {
                catButton = buttonObj.AddComponent<CategoryButton>();
            }
            
            // Initialize the button
            catButton.Initialize(category, this, inactiveCategoryColor);
            
            // Track the button
            categoryButtons.Add(catButton);
        }
        
        Debug.Log($"Created {categories.Count} category buttons");
    }
    
    /// <summary>
    /// Called when a category button is clicked
    /// </summary>
    public void OnCategoryButtonClicked(string categoryName)
    {
        Debug.Log($"Category clicked: {categoryName}");
        
        // Update current category
        currentCategory = categoryName;
        
        // Update visual state of all category buttons
        foreach (CategoryButton btn in categoryButtons)
        {
            bool isActive = btn.GetCategoryName() == categoryName;
            btn.SetActive(isActive, activeCategoryColor, inactiveCategoryColor);
        }
        
        // Update subcategory dropdown for this category
        UpdateSubcategoryDropdown();
        
        // Reset subcategory to "All"
        currentSubcategory = "All";
        if (subcategoryDropdown != null)
        {
            subcategoryDropdown.value = 0;
        }
        
        // Filter and display items
        FilterAndDisplayItems();
    }
    
    /// <summary>
    /// Updates the subcategory dropdown based on current category
    /// </summary>
    private void UpdateSubcategoryDropdown()
    {
        if (subcategoryDropdown == null) return;
        
        // Get subcategories for current category
        List<string> subcategories = csvReader.GetSubcategoriesForCategory(allItems, currentCategory);
        
        // Clear and repopulate dropdown
        subcategoryDropdown.ClearOptions();
        subcategoryDropdown.AddOptions(subcategories);
        
        Debug.Log($"Updated subcategory dropdown with {subcategories.Count} options for category '{currentCategory}'");
    }
    
    /// <summary>
    /// Called when subcategory dropdown value changes
    /// </summary>
    private void OnSubcategoryChanged(int index)
    {
        if (subcategoryDropdown == null) return;
        
        currentSubcategory = subcategoryDropdown.options[index].text;
        Debug.Log($"Subcategory changed to: {currentSubcategory}");
        
        FilterAndDisplayItems();
    }
    
    /// <summary>
    /// Filters items based on current category and subcategory
    /// </summary>
    private void FilterAndDisplayItems()
    {
        // Start with all items in current category
        filteredItems = allItems.FindAll(item => 
            item.category.Equals(currentCategory, System.StringComparison.OrdinalIgnoreCase)
        );
        
        // Further filter by subcategory if not "All"
        if (currentSubcategory != "All")
        {
            filteredItems = filteredItems.FindAll(item =>
                item.subcategory.Equals(currentSubcategory, System.StringComparison.OrdinalIgnoreCase)
            );
        }
        
        // Clear existing item buttons
        ClearScrollView();
        
        // Create buttons for filtered items
        foreach (ItemData item in filteredItems)
        {
            CreateItemButton(item);
        }
        
        Debug.Log($"Displaying {filteredItems.Count} items (Category: {currentCategory}, Subcategory: {currentSubcategory})");
        
        // Display first item if available
        if (filteredItems.Count > 0)
        {
            DisplayItemDetails(filteredItems[0]);
        }
        else
        {
            ClearDisplayPanel();
        }
    }
    
    /// <summary>
    /// Creates a single item button in the scroll view
    /// </summary>
    private void CreateItemButton(ItemData data)
    {
        GameObject buttonObj = Instantiate(buttonPrefab, scrollViewContent);
        buttonObj.name = $"Button_{data.title}";
        
        ItemButton itemButton = buttonObj.GetComponent<ItemButton>();
        if (itemButton == null)
        {
            itemButton = buttonObj.AddComponent<ItemButton>();
        }
        
        itemButton.Initialize(data, this);
    }
    
    /// <summary>
    /// Updates the display panel with selected item's details
    /// </summary>
    public void DisplayItemDetails(ItemData data)
    {
        if (data == null) return;
        
        currentlyDisplayedItem = data;
        
        // Update title
        if (displayTitle != null)
        {
            displayTitle.text = data.title;
        }
        
        // Update description
        if (displayDescription != null)
        {
            displayDescription.text = data.description;
        }
        
        // Update image
        if (displayImage != null && !string.IsNullOrEmpty(data.imageName))
        {
            Sprite sprite = Resources.Load<Sprite>($"Images/{data.imageName}");
            if (sprite != null)
            {
                displayImage.sprite = sprite;
                displayImage.gameObject.SetActive(true);
            }
            else
            {
                Debug.LogWarning($"Display image '{data.imageName}' not found!");
                displayImage.gameObject.SetActive(false);
            }
        }
        
        Debug.Log($"Displaying: {data.title} (Category: {data.category}, Subcategory: {data.subcategory})");
    }
    
    /// <summary>
    /// Clears the display panel
    /// </summary>
    private void ClearDisplayPanel()
    {
        if (displayTitle != null) displayTitle.text = "No items in this category";
        if (displayDescription != null) displayDescription.text = "";
        if (displayImage != null) displayImage.gameObject.SetActive(false);
        currentlyDisplayedItem = null;
    }
    
    /// <summary>
    /// Called when "Select This Entry" button is clicked
    /// </summary>
  private void OnSelectEntryClicked()
{
    if (currentlyDisplayedItem == null)
    {
        Debug.LogWarning("No item currently displayed!");
        return;
    }
    
    Debug.Log($"========== SELECTION PROCESS START ==========");
    Debug.Log($"[DatabaseUI] Item selected: {currentlyDisplayedItem.title}");
    Debug.Log($"[DatabaseUI] dialogueMessage value: '{currentlyDisplayedItem.dialogueMessage}'");
    
    // Check BEFORE setting
    string beforeValue = DialogueLua.GetVariable("selectedMonster").asString;
    Debug.Log($"[DatabaseUI] BEFORE setting - selectedMonster = '{beforeValue}'");
    
    // Set Lua variable
    DialogueLua.SetVariable("selectedMonster", currentlyDisplayedItem.dialogueMessage);
    Debug.Log($"[DatabaseUI] SetVariable called with: '{currentlyDisplayedItem.dialogueMessage}'");
    
    // Check IMMEDIATELY after setting
    string afterValue = DialogueLua.GetVariable("selectedMonster").asString;
    Debug.Log($"[DatabaseUI] IMMEDIATELY AFTER setting - selectedMonster = '{afterValue}'");
    
    // Check if it matches what we expect
    if (afterValue == currentlyDisplayedItem.dialogueMessage)
    {
        Debug.Log($"[DatabaseUI] ✓ Variable set successfully!");
    }
    else
    {
        Debug.LogError($"[DatabaseUI] ✗ Variable MISMATCH! Expected: '{currentlyDisplayedItem.dialogueMessage}', Got: '{afterValue}'");
    }
    
    // USE COROUTINE to delay the message
    StartCoroutine(SendMessageAfterDelay());
    
    Debug.Log($"========== SELECTION PROCESS END ==========");
    
    // Hide button
    EnableSelectButton(false);
}

// Coroutine to send message after ensuring variable is set
private System.Collections.IEnumerator SendMessageAfterDelay()
{
    // Wait TWO frames to ensure full synchronization
    yield return null;
    yield return null;
    
    // Verify one more time before sending message
    string finalValue = DialogueLua.GetVariable("selectedMonster").asString;
    Debug.Log($"[DatabaseUI] RIGHT BEFORE sending message - selectedMonster = '{finalValue}'");
    
    // IMPORTANT: Update the Dialogue System's internal state
    DialogueManager.Instance.MasterDatabase.SyncAll();
    
    // Double-check after sync
    finalValue = DialogueLua.GetVariable("selectedMonster").asString;
    Debug.Log($"[DatabaseUI] AFTER SyncAll - selectedMonster = '{finalValue}'");
    
    // Send message to Dialogue System
    PixelCrushers.DialogueSystem.Sequencer.Message("monsterSelected");
    Debug.Log("[DatabaseUI] Message 'monsterSelected' sent to Dialogue System");
}
    
    /// <summary>
    /// Enable or disable the "Select This Entry" button
    /// </summary>
    public void EnableSelectButton(bool enable)
    {
        if (selectEntryButton != null)
        {
            selectEntryButton.gameObject.SetActive(enable);
        }
    }
    
    /// <summary>
    /// Open the database UI and lock navigation buttons
    /// </summary>
    public void OpenDatabase()
    {
        // Show the database canvas
        if (databaseCanvas != null)
        {
            databaseCanvas.enabled = true;
            Debug.Log("Database canvas enabled");
        }
        else
        {
            Debug.LogWarning("Database Canvas not assigned!");
        }
        
        // Lock navigation buttons
        LockNavigationButtons(true);
    }
    
    /// <summary>
    /// Close the database UI and unlock navigation buttons
    /// </summary>
    public void CloseDatabase()
    {
        // Hide the database canvas
        if (databaseCanvas != null)
        {
            databaseCanvas.enabled = false;
            Debug.Log("Database canvas disabled");
        }
        
        // Unlock navigation buttons
        LockNavigationButtons(false);
    }
    
    /// <summary>
    /// Lock or unlock navigation buttons to prevent leaving the database during selection
    /// </summary>
    /// <param name="locked">True to lock (disable), false to unlock (enable)</param>
    private void LockNavigationButtons(bool locked)
    {
        // Method 1: Disable individual buttons
        if (navigationButtons != null && navigationButtons.Length > 0)
        {
            foreach (Button btn in navigationButtons)
            {
                if (btn != null)
                {
                    btn.interactable = !locked;
                }
            }
            Debug.Log($"Navigation buttons {(locked ? "locked" : "unlocked")} ({navigationButtons.Length} buttons)");
        }
        
        // Method 2: Disable Graphics Raycaster on navigation canvas (if assigned)
        if (navigationRaycaster != null)
        {
            navigationRaycaster.enabled = !locked;
            Debug.Log($"Navigation canvas raycaster {(locked ? "disabled" : "enabled")}");
        }
        
        // Warning if neither method is configured
        if ((navigationButtons == null || navigationButtons.Length == 0) && navigationRaycaster == null)
        {
            Debug.LogWarning("No navigation buttons or canvas assigned to lock/unlock!");
        }
    }
    
    /// <summary>
    /// Public method to programmatically set category
    /// Can be called from dialogue system or other scripts
    /// </summary>
    public void SetCategory(string categoryName)
    {
        OnCategoryButtonClicked(categoryName);
    }
    
    /// <summary>
    /// Clears all item buttons from the scroll view
    /// </summary>
    private void ClearScrollView()
    {
        foreach (Transform child in scrollViewContent)
        {
            Destroy(child.gameObject);
        }
    }
    
    /// <summary>
    /// Public method to reload the database
    /// </summary>
    public void ReloadDatabase()
    {
        LoadAndPopulateUI();
    }
}