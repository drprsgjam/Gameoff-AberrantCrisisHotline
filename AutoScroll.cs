using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class AutoScroll : MonoBehaviour
{
    public ScrollRect scrollRect;
    public TextMeshProUGUI textComponent; // Or use Text for legacy UI
    
    private string lastText = "";

    void Update()
    {
        // Check if text has changed
        if (textComponent.text != lastText)
        {
            lastText = textComponent.text;
            StartCoroutine(ScrollToBottom());
        }
    }

    private IEnumerator ScrollToBottom()
    {
        // Wait for layout to rebuild
        yield return new WaitForEndOfFrame();
        
        // Force canvas update
        Canvas.ForceUpdateCanvases();
        
        // Scroll to bottom (0 = bottom, 1 = top)
        scrollRect.verticalNormalizedPosition = 0f;
    }
}