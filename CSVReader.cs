using System.Collections.Generic;
using UnityEngine;
using System.IO;
using System.Linq;

/// <summary>
/// Reads and parses CSV files containing item data.
/// Place your CSV file in Resources folder (e.g., Resources/ItemDatabase.csv)
/// </summary>
public class CSVReader : MonoBehaviour
{
    [Header("CSV Settings")]
    [Tooltip("Name of the CSV file in Resources folder (without .csv extension)")]
    public string csvFileName = "ItemDatabase";
    
    /// <summary>
    /// Loads all items from the CSV file
    /// Returns a list of ItemData objects
    /// </summary>
    public List<ItemData> LoadItemsFromCSV()
    {
        List<ItemData> items = new List<ItemData>();
        
        // Load the CSV file from Resources folder
        TextAsset csvFile = Resources.Load<TextAsset>(csvFileName);
        
        if (csvFile == null)
        {
            Debug.LogError($"CSV file '{csvFileName}' not found in Resources folder!");
            return items;
        }
        
        // Split the file into lines
        string[] lines = csvFile.text.Split('\n');
        
        if (lines.Length <= 1)
        {
            Debug.LogWarning("CSV file is empty or only contains headers!");
            return items;
        }
        
        // Start from index 1 to skip the header row
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            
            // Skip empty lines
            if (string.IsNullOrEmpty(line))
                continue;
            
            // Split the line by comma (handle basic CSV parsing)
            string[] values = line.Split(',');
            
            // Check for 6 columns (with category and subcategory)
            if (values.Length >= 6)
            {
                string title = values[0].Trim();
                string description = values[1].Trim();
                string imageName = values[2].Trim();
                string dialogueMessage = values[3].Trim();
                string category = values[4].Trim();
                string subcategory = values[5].Trim();
                
                // Create new ItemData and add to list
                ItemData newItem = new ItemData(title, description, imageName, dialogueMessage, category, subcategory);
                items.Add(newItem);
                
                Debug.Log($"Loaded item: {title} (Category: {category}, Subcategory: {subcategory})");
            }
            else if (values.Length >= 5)
            {
                // Backwards compatible - if no subcategory, default to "all"
                string title = values[0].Trim();
                string description = values[1].Trim();
                string imageName = values[2].Trim();
                string dialogueMessage = values[3].Trim();
                string category = values[4].Trim();
                
                ItemData newItem = new ItemData(title, description, imageName, dialogueMessage, category, "all");
                items.Add(newItem);
                
                Debug.LogWarning($"Item {title} has no subcategory - defaulting to 'all'");
            }
            else if (values.Length >= 4)
            {
                // Very old format - default both category and subcategory
                string title = values[0].Trim();
                string description = values[1].Trim();
                string imageName = values[2].Trim();
                string dialogueMessage = values[3].Trim();
                
                ItemData newItem = new ItemData(title, description, imageName, dialogueMessage, "all", "all");
                items.Add(newItem);
                
                Debug.LogWarning($"Item {title} has no category/subcategory - defaulting to 'all'");
            }
            else
            {
                Debug.LogWarning($"Line {i} doesn't have enough columns (need 4-6). Skipping.");
            }
        }
        
        Debug.Log($"Successfully loaded {items.Count} items from CSV!");
        return items;
    }
    
    /// <summary>
    /// Gets all unique main categories from the loaded items
    /// </summary>
    public List<string> GetUniqueCategories(List<ItemData> items)
    {
        HashSet<string> categories = new HashSet<string>();
        
        foreach (ItemData item in items)
        {
            if (!string.IsNullOrEmpty(item.category))
            {
                categories.Add(item.category);
            }
        }
        
        List<string> sortedCategories = new List<string>(categories);
        sortedCategories.Sort();
        
        return sortedCategories;
    }
    
    /// <summary>
    /// Gets all unique subcategories for a specific main category
    /// </summary>
    public List<string> GetSubcategoriesForCategory(List<ItemData> items, string mainCategory)
    {
        HashSet<string> subcategories = new HashSet<string>();
        
        foreach (ItemData item in items)
        {
            if (item.category.Equals(mainCategory, System.StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrEmpty(item.subcategory))
                {
                    subcategories.Add(item.subcategory);
                }
            }
        }
        
        List<string> sortedSubcategories = new List<string>(subcategories);
        sortedSubcategories.Sort();
        
        // Add "All" at the beginning
        sortedSubcategories.Insert(0, "All");
        
        return sortedSubcategories;
    }
}