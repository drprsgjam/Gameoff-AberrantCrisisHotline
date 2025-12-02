using UnityEngine;
using UnityEngine.UI;

public class TextureChanger : MonoBehaviour
{
    [Header("Texture Folder Path")]
    [Tooltip("Path relative to Resources folder (e.g., 'Textures/DialogueImages')")]
    public string textureFolderPath = "Textures/DialogueImages";
    
    [Header("Target Component")]
    public RawImage targetImage; // For UI.RawImage
    // OR
    public Renderer targetRenderer; // For 3D objects with Materials
    
    [Header("Optional: Cache loaded textures")]
    public bool cacheTextures = true;
    
    // Cache to avoid reloading the same texture multiple times
    private System.Collections.Generic.Dictionary<string, Texture2D> textureCache = 
        new System.Collections.Generic.Dictionary<string, Texture2D>();
    
    // This method will be called by Dialogue System's SendMessage
    // textureName is the filename WITHOUT extension (e.g., "Texture1Name")
    public void ChangeTexture(string textureName)
    {
        Debug.Log("ChangeTexture called with name: " + textureName);
        
        if (string.IsNullOrEmpty(textureName))
        {
            Debug.LogError("Texture name is empty!");
            return;
        }
        
        Texture2D texture = LoadTexture(textureName);
        
        if (texture == null)
        {
            Debug.LogError($"Failed to load texture: {textureName} from Resources/{textureFolderPath}/");
            return;
        }
        
        ApplyTexture(texture);
    }
    
    // Load texture from Resources folder
    private Texture2D LoadTexture(string textureName)
    {
        // Check cache first
        if (cacheTextures && textureCache.ContainsKey(textureName))
        {
            Debug.Log($"Using cached texture: {textureName}");
            return textureCache[textureName];
        }
        
        // Build the full path: Resources/textureFolderPath/textureName
        string fullPath = string.IsNullOrEmpty(textureFolderPath) 
            ? textureName 
            : textureFolderPath + "/" + textureName;
        
        Debug.Log($"Loading texture from: Resources/{fullPath}");
        
        // Load from Resources (don't include "Resources/" in the path or file extension)
        Texture2D loadedTexture = Resources.Load<Texture2D>(fullPath);
        
        if (loadedTexture != null && cacheTextures)
        {
            textureCache[textureName] = loadedTexture;
            Debug.Log($"Texture loaded and cached: {textureName}");
        }
        
        return loadedTexture;
    }
    
    private void ApplyTexture(Texture2D texture)
    {
        // For UI RawImage
        if (targetImage != null)
        {
            targetImage.texture = texture;
            Debug.Log($"Texture applied to RawImage: {texture.name}");
        }
        
        // For 3D object with Renderer
        if (targetRenderer != null)
        {
            targetRenderer.material.mainTexture = texture;
            Debug.Log($"Texture applied to Renderer: {texture.name}");
        }
        
        if (targetImage == null && targetRenderer == null)
        {
            Debug.LogWarning("No target assigned! Set either targetImage or targetRenderer in Inspector.");
        }
    }
    
    // Optional: Clear the texture cache to free memory
    public void ClearCache()
    {
        textureCache.Clear();
        Debug.Log("Texture cache cleared");
    }
}
