using UnityEngine;
using PixelCrushers.DialogueSystem;

/// <summary>
/// Bridge between Dialogue System and the Database UI
/// Handles opening/closing the database and enabling selection mode
/// </summary>
public class DialogueSystemBridge : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to your DatabaseUIManager (the book UI)")]
    public DatabaseUIManager databaseUI;
    
    /// <summary>
    /// Opens the database and enables selection mode
    /// Call this from Dialogue System Sequence or Script
    /// </summary>
    public void OpenDatabaseForSelection()
    {
        if (databaseUI == null)
        {
            Debug.LogError("DatabaseUIManager reference is missing!");
            return;
        }
        
        Debug.Log("Opening database for monster selection...");
        
        // Open the database UI
        databaseUI.OpenDatabase();
        
        // Enable the "Select This Entry" button
        databaseUI.EnableSelectButton(true);
    }
    
    /// <summary>
    /// Closes the database
    /// Called automatically after selection, but can be called manually if needed
    /// </summary>
    public void CloseDatabase()
    {
        if (databaseUI != null)
        {
            databaseUI.CloseDatabase();
            databaseUI.EnableSelectButton(false);
        }
    }
    
    /// <summary>
    /// Example method that can be called from Dialogue System using sequencer command
    /// Sequencer: {{default}}; OpenBookForSelection()@Message(Subtitle)
    /// </summary>
    public void OnConversationStart()
    {
        // You can add any initialization here if needed
        Debug.Log("Dialogue System Bridge Ready");
    }
}