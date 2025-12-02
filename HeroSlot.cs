using UnityEngine;
using UnityEngine.UI;

public class HeroSlot : MonoBehaviour
{
    [Header("Hero Image GameObjects")]
    public GameObject[] heroImageObjects; // 0=empty, 1-5=hero images (assign in Inspector)
    
    private int currentHeroID = 0;
    private int slotIndex = 0; // Track which slot this is
    
    void Awake()
    {
        if (heroImageObjects.Length != 6)
        {
            Debug.LogError("HeroSlot requires exactly 6 Image GameObjects (0=empty, 1-5=heroes)");
        }
    }
    
    public void SetSlotIndex(int index)
    {
        slotIndex = index;
    }
    
    public int GetSlotIndex()
    {
        return slotIndex;
    }
    
    public void SetHero(int heroID)
    {
        if (heroID < 0 || heroID >= heroImageObjects.Length)
        {
            Debug.LogError($"Invalid hero ID: {heroID}");
            return;
        }
        
        // Deactivate current hero image
        if (currentHeroID >= 0 && currentHeroID < heroImageObjects.Length)
        {
            heroImageObjects[currentHeroID].SetActive(false);
        }
        
        // Activate new hero image
        currentHeroID = heroID;
        heroImageObjects[heroID].SetActive(true);
        
        Debug.Log($"Slot {slotIndex} now showing hero {heroID}");
    }
    
    public int GetHeroID()
    {
        return currentHeroID;
    }
    
    public bool IsEmpty()
    {
        return currentHeroID == 0;
    }
    
    // Optional: Click on slot to remove hero
    public void OnSlotClicked()
    {
        if (!IsEmpty())
        {
            // Notify IncidentManager to remove this hero
            IncidentManager manager = FindFirstObjectByType<IncidentManager>();
            if (manager != null)
            {
                manager.RemoveHeroFromSlot(slotIndex);
            }
        }
    }
}