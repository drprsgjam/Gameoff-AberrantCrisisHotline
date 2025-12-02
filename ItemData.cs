using UnityEngine;

/// <summary>
/// Data container for each item in the database.
/// This holds the information for a single button/item.
/// </summary>
[System.Serializable]
public class ItemData
{
    public string title;
    public string description;
    public string imageName;
    public string dialogueMessage; // Monster/plant name to send to Dialogue System
    public string category; // Main category (races, damage, skin, organs)
    public string subcategory; // Subcategory for additional filtering (humanoid, magical, etc.)
    
    // Updated constructor to include category and subcategory
    public ItemData(string title, string description, string imageName, string dialogueMessage, string category, string subcategory)
    {
        this.title = title;
        this.description = description;
        this.imageName = imageName;
        this.dialogueMessage = dialogueMessage;
        this.category = category;
        this.subcategory = subcategory;
    }
}