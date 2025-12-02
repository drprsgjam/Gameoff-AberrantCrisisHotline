using UnityEngine;
using UnityEngine.UI;

public class HeroButton : MonoBehaviour
{
    [Header("Hero Info")]
    public int heroID; // 1-5
    public string heroName;

    [Header("Visual Feedback")]
    public Image heroPortrait;
    public GameObject selectedIndicator; // Optional highlight/checkmark
    public Color normalColor = Color.white;
    public Color selectedColor = Color.green;
    public Color unavailableColor = Color.gray;

    private Button button;
    private IncidentManager incidentManager;
    private bool isSelected = false;

    void Awake()
    {
        button = GetComponent<Button>();
    }

    void Start()
    {
        incidentManager = FindFirstObjectByType<IncidentManager>();

        if (selectedIndicator != null)
        {
            selectedIndicator.SetActive(false);
        }

        // Visible but disabled at start
        //button.interactable = false;

        // Keep normal color (not grayed out visually, just not clickable)
        if (heroPortrait != null)
        {
            heroPortrait.color = normalColor;
        }
    }



    // Call this when incident window opens/closes


    public void ResetSelection()
    {
        UpdateVisualState(false, true);
    }

    public void UpdateVisualState(bool selected, bool available)
    {
        Debug.Log($"[HeroButton {heroID}] UpdateVisualState called - selected: {selected}, available: {available}");
        Debug.Log($"Stack trace: {System.Environment.StackTrace}");

        isSelected = selected;

        if (heroPortrait != null)
        {
            if (!available)
            {
                heroPortrait.color = unavailableColor;
            }
            else if (selected)
            {
                heroPortrait.color = selectedColor;
            }
            else
            {
                heroPortrait.color = normalColor;
            }
        }

        if (selectedIndicator != null)
        {
            selectedIndicator.SetActive(selected);
        }

        // Disable button if not available
        button.interactable = available;
    }

    public void SetAvailable(bool available)
    {
        Debug.Log($"[HeroButton {heroID}] SetAvailable called with: {available}");
        Debug.Log($"Stack trace: {System.Environment.StackTrace}");
        UpdateVisualState(isSelected, available);

    }


void OnDisable()
{
    Debug.LogError($"[HeroButton {heroID}] GameObject DISABLED!");
    Debug.Log($"Stack trace: {System.Environment.StackTrace}");
}

void OnEnable()
{
    Debug.Log($"[HeroButton {heroID}] GameObject ENABLED!");
    Debug.Log($"Stack trace: {System.Environment.StackTrace}");
}
}