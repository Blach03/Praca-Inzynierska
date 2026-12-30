using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class InventoryUI : MonoBehaviour
{
    [Header("Referencje UI")]
    public Transform contentParent;
    public GameObject inventorySlotPrefab;

    public CraftingDetailsPanel craftingDetailsPanel;
    private string lastSelectedResourceName;

    public void SetupInventory()
    {
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }

        if (PlayerInventory.Instance == null) return;
        if (craftingDetailsPanel != null) craftingDetailsPanel.ClearDetails();

        List<ResourceData> allResources = PlayerInventory.Instance.GetAllGameResources();

        foreach (ResourceData resource in allResources)
        {
            if (resource.canBeStoredInInventory == false) continue;

            if (!IsResourceUnlocked(resource)) continue;

            GameObject slotGO = Instantiate(inventorySlotPrefab, contentParent);

            Image itemIcon = slotGO.transform.Find("Icon")?.GetComponent<Image>();
            TextMeshProUGUI nameText = slotGO.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI countText = slotGO.transform.Find("CountText")?.GetComponent<TextMeshProUGUI>();
            Button slotButton = slotGO.GetComponentInChildren<Button>();

            if (nameText != null) nameText.text = resource.resourceName;
            if (itemIcon != null && resource.icon != null) itemIcon.sprite = resource.icon;

            int count = PlayerInventory.Instance.GetItemCount(resource);
            if (countText != null) countText.text = count.ToString();

            if (slotButton != null)
            {
                ResourceData capturedResource = resource;
                slotButton.onClick.AddListener(() => SelectResource(capturedResource));

                if (lastSelectedResourceName == resource.resourceName)
                {
                    craftingDetailsPanel.DisplayItem(resource);
                }
            }
        }
    }

    private bool IsResourceUnlocked(ResourceData resource)
    {
        if (string.IsNullOrEmpty(resource.requiredTechId)) return true;

        if (TechTreeManager.Instance == null)
        {
            TechTreeManager foundManager = Object.FindFirstObjectByType<TechTreeManager>(FindObjectsInactive.Include);
            if (foundManager != null)
            {
                TechTreeManager.Instance = foundManager;
            }
        }

        if (TechTreeManager.Instance != null)
        {
            return TechTreeManager.Instance.IsResearched(resource.requiredTechId);
        }

        return TechTreeManager.GetResearchedIdsSnapshot().Contains(resource.requiredTechId);
    }


    private void SelectResource(ResourceData resource)
    {
        lastSelectedResourceName = resource.resourceName;
        craftingDetailsPanel.DisplayItem(resource);
    }


    public void UpdateInventoryCounts()
    {
        if (PlayerInventory.Instance == null) return;

        for (int i = 0; i < contentParent.childCount; i++)
        {
            Transform slot = contentParent.GetChild(i);

        }

    }
}