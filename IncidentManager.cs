using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using AC;
using TMPro;
using Button = UnityEngine.UI.Button;

public class IncidentManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject heroSelectionWindow;
    public TextMeshProUGUI incidentTitleText;
    public TextMeshProUGUI incidentDescriptionText;
    public Transform slotContainer; // Parent object where slots will spawn
    
    [Header("Prefab")]
    public GameObject heroSlotPrefab; // Drag your slot prefab here
    
    [Header("Hero Buttons (outside popup)")]
    public UnityEngine.UI.Button[] heroButtons; // Buttons that select heroes
    public HeroButton[] heroButtonScripts; // Optional: for visual feedback
    
    [Header("Data")]
    public TextAsset incidentCSV;
    
    [Header("ActionList Asset")]
    public ActionListAsset missionStartActionList;
    
    private Dictionary<string, IncidentData> incidents = new Dictionary<string, IncidentData>();
    private string currentEventID;
    private List<int> selectedHeroes = new List<int>();
    private List<HeroSlot> activeSlots = new List<HeroSlot>(); // Track instantiated slots
    
    // ========== FIX: Track the current marker ==========
    private IncidentMarker currentMarker;
    
    void Start()
    {
        LoadIncidentData();
        heroSelectionWindow.SetActive(false);
        
        // Setup hero button listeners
        for (int i = 0; i < heroButtons.Length; i++)
        {
            int heroID = i + 1; // Heroes are 1-5, not 0-4
            heroButtons[i].onClick.AddListener(() => SelectHero(heroID));
        }
        
        // Disable buttons at start (no incident open)
        SetHeroButtonsInteractable(false);
    }
    
    void LoadIncidentData()
    {
        Debug.Log("LoadIncidentData() started");
        
        if (incidentCSV == null)
        {
            Debug.LogError("incidentCSV is not assigned in Inspector!");
            return;
        }
        
        string[] lines = incidentCSV.text.Split('\n');
        
        // Skip header row
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrEmpty(lines[i])) continue;
            
            string[] values = lines[i].Split(',');
            
            IncidentData data = new IncidentData
            {
                eventID = values[0].Trim(),
                title = values[1].Trim(),
                description = values[2].Trim(),
                requiredHeroes = int.Parse(values[3].Trim()),
                rewardGold = int.Parse(values[4].Trim()),
                difficulty = values[5].Trim()
            };
            
            incidents[data.eventID] = data;
        }
        
        Debug.Log($"Loaded {incidents.Count} incidents");
    }
    
    // ========== FIX: Modified to accept marker reference ==========
    public void OpenIncidentWindow(string eventID, IncidentMarker marker = null)
    {
        if (!incidents.ContainsKey(eventID))
        {
            Debug.LogError($"Event ID '{eventID}' not found in incident data!");
            return;
        }
        
        // Store reference to the marker that opened this window
        currentMarker = marker;
        
        currentEventID = eventID;
        IncidentData incident = incidents[eventID];
        
        // Update UI
        incidentTitleText.text = incident.title;
        incidentDescriptionText.text = incident.description;
        
        // Reset hero selection
        selectedHeroes.Clear();
        
        // Destroy old slots and create new ones
        CreateSlots(incident.requiredHeroes);
        
        // Enable hero buttons
        SetHeroButtonsInteractable(true);
        
        // Show window
        heroSelectionWindow.SetActive(true);
        
        Debug.Log($"Opened incident: {incident.title} (requires {incident.requiredHeroes} heroes)");
    }
    
    // ========== OVERLOAD: Keep backwards compatibility ==========
    public void OpenIncidentWindow(string eventID)
    {
        // Try to find the marker by ID if not provided
        IncidentMarker[] markers = FindObjectsByType<IncidentMarker>(FindObjectsSortMode.None);
        IncidentMarker marker = System.Array.Find(markers, m => m.markerID == eventID);
        
        OpenIncidentWindow(eventID, marker);
    }
    
    void CreateSlots(int numberOfSlots)
    {
        // Clear existing slots
        DestroyAllSlots();
        
        // Create new slots
        for (int i = 0; i < numberOfSlots; i++)
        {
            GameObject slotObj = Instantiate(heroSlotPrefab, slotContainer);
            HeroSlot slot = slotObj.GetComponent<HeroSlot>();
            
            if (slot != null)
            {
                slot.SetSlotIndex(i);
                slot.SetHero(0); // Start with empty state
                activeSlots.Add(slot);
                
                // Optional: Add click listener to slot
                Button slotButton = slotObj.GetComponent<Button>();
                if (slotButton != null)
                {
                    int index = i; // Capture for closure
                    slotButton.onClick.AddListener(() => OnSlotClicked(index));
                }
            }
        }
        
        Debug.Log($"Created {numberOfSlots} slots");
    }
    
    void DestroyAllSlots()
    {
        foreach (HeroSlot slot in activeSlots)
        {
            if (slot != null)
            {
                Destroy(slot.gameObject);
            }
        }
        activeSlots.Clear();
    }
    
    public void SelectHero(int heroID)
    {
        // Check if window is open
        if (!heroSelectionWindow.activeSelf)
        {
            Debug.Log("No incident selected! Open an incident first.");
            return;
        }

        IncidentData incident = incidents[currentEventID];
        
        // If already at max heroes, replace first slot
        if (selectedHeroes.Count >= incident.requiredHeroes)
        {
            Debug.Log($"Replacing first slot with Hero {heroID}");
            selectedHeroes[0] = heroID;
            UpdateHeroSlotDisplay();
            Debug.Log($"Hero {heroID} replaced in slot 0");
            return;
        }
        
        // Check if hero already selected
        if (selectedHeroes.Contains(heroID))
        {
            Debug.Log($"Hero {heroID} already selected!");
            return;
        }
        
        // Add hero to list
        selectedHeroes.Add(heroID);
        UpdateHeroSlotDisplay();
        Debug.Log($"Hero {heroID} selected (total: {selectedHeroes.Count}/{incident.requiredHeroes})");
    }
    
    public void RemoveHeroFromSlot(int slotIndex)
    {
        if (slotIndex >= 0 && slotIndex < selectedHeroes.Count)
        {
            int removedHeroID = selectedHeroes[slotIndex];
            selectedHeroes.RemoveAt(slotIndex);
            UpdateHeroSlotDisplay();
            Debug.Log($"Removed hero {removedHeroID} from slot {slotIndex}");
        }
    }
    
    public void OnSlotClicked(int slotIndex)
    {
        if (slotIndex < selectedHeroes.Count)
        {
            RemoveHeroFromSlot(slotIndex);
        }
    }
    
    void UpdateHeroSlotDisplay()
    {
        for (int i = 0; i < activeSlots.Count; i++)
        {
            if (i < selectedHeroes.Count)
            {
                activeSlots[i].SetHero(selectedHeroes[i]);
            }
            else
            {
                activeSlots[i].SetHero(0); // Empty state
            }
        }
    }
    
    void SetHeroButtonsInteractable(bool interactable)
    {
        foreach (Button btn in heroButtons)
        {
            btn.interactable = interactable;
        }
        
        // Optional: Update visual feedback on HeroButton scripts
        if (heroButtonScripts != null && heroButtonScripts.Length > 0)
        {
            foreach (HeroButton heroBtn in heroButtonScripts)
            {
                if (heroBtn != null)
                {
                    heroBtn.SetAvailable(interactable);
                }
            }
        }
    }
    
    public void ConfirmDispatch()
    {
        IncidentData incident = incidents[currentEventID];
        
        if (selectedHeroes.Count < incident.requiredHeroes)
        {
            Debug.Log($"Need {incident.requiredHeroes} heroes, only {selectedHeroes.Count} selected!");
            return;
        }
        
        // Store selected heroes in AC Global Variables (indices 2-7)
        AC.GlobalVariables.SetStringValue(2, currentEventID); // MissionEventID
        AC.GlobalVariables.SetIntegerValue(3, selectedHeroes.Count); // MissionHeroCount
        
        // Store individual hero IDs
        for (int i = 0; i < selectedHeroes.Count; i++)
        {
            AC.GlobalVariables.SetIntegerValue(4 + i, selectedHeroes[i]);
        }
        
        // Clear unused hero slots
        for (int i = selectedHeroes.Count; i < 4; i++)
        {
            AC.GlobalVariables.SetIntegerValue(4 + i, 0);
        }
        
        Debug.Log($"✓ Saved to AC Variables: Event={currentEventID}, Heroes={selectedHeroes.Count}");
        
        // ========== FIX: Notify marker of successful dispatch ==========
        if (currentMarker != null)
        {
            currentMarker.OnMissionDispatched();
            Debug.Log($"✓ Notified marker: Mission dispatched");
        }
        
        // Close window and cleanup
        heroSelectionWindow.SetActive(false);
        DestroyAllSlots();
        
        // Clear current marker reference
        currentMarker = null;
        
        // FIRST: Run ActionList to open windows/prepare UI
        if (missionStartActionList != null)
        {
            AdvGame.RunActionListAsset(missionStartActionList);
            Debug.Log($"✓ Triggered MissionStart ActionList");
        }
        else
        {
            Debug.LogError("✗ MissionStart ActionList Asset not assigned!");
        }
        
        // SECOND: Start Dialogue System conversation
        PixelCrushers.DialogueSystem.DialogueManager.StartConversation(currentEventID);
        Debug.Log($"✓ Started Dialogue System conversation: {currentEventID}");
        
        Debug.Log($"✓ Dispatched {selectedHeroes.Count} heroes to '{incident.title}'");
    }
    
    // ========== FIX: Notify marker when window closes without dispatch ==========
    public void CloseWindow()
    {
        // Notify the marker that window closed without dispatching
        if (currentMarker != null)
        {
            currentMarker.OnIncidentWindowClosed();
            Debug.Log($"✓ Notified marker: Window closed without dispatch");
        }
        
        heroSelectionWindow.SetActive(false);
        DestroyAllSlots();
        SetHeroButtonsInteractable(false);
        
        // Clear current marker reference
        currentMarker = null;
    }
}

[System.Serializable]
public class IncidentData
{
    public string eventID;
    public string title;
    public string description;
    public int requiredHeroes;
    public int rewardGold;
    public string difficulty;
}