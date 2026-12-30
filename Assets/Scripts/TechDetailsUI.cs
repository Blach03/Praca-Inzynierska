using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class TechDetailsUI : MonoBehaviour
{
    public static TechDetailsUI Instance;

    [Header("UI Elements")]
    public Image mainIcon;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI descriptionText;
    public GameObject costPrefab; 
    public Transform costContainer;
    public Image[] previewImages; 
    public GameObject panel;
    public Image explanationImage; 

    public Button researchButton;
    public TextMeshProUGUI costHeaderLabel; 
    public GameObject costScrollArea; 

    private TechnologyNode activeNode;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject); 
    }

    void Start()
    {
        panel.SetActive(false); 
    }

    public void Open(TechnologyNode node)
    {
        activeNode = node;
        panel.SetActive(true);

        titleText.text = node.name;
        descriptionText.text = node.description;
        mainIcon.sprite = LoadSprite(node.iconName);

        if (!string.IsNullOrEmpty(node.explanationSpriteName))
        {
            Sprite expSprite = LoadSprite(node.explanationSpriteName);
            if (expSprite != null)
            {
                explanationImage.gameObject.SetActive(true);
                explanationImage.sprite = expSprite;
            }
            else
            {
                explanationImage.gameObject.SetActive(false);
            }
        }
        else
        {
            explanationImage.gameObject.SetActive(false);
        }

        foreach (Transform child in costContainer) Destroy(child.gameObject);

        if (node.cost != null)
        {
            foreach (var cost in node.cost)
            {
                GameObject go = Instantiate(costPrefab, costContainer);

                var icon = go.GetComponentInChildren<Image>();
                var text = go.GetComponentInChildren<TextMeshProUGUI>();


                string fullPath = "Items/" + cost.resource;
                ResourceData data = Resources.Load<ResourceData>(fullPath);


                if (data != null)
                {
                    int invCount = PlayerInventory.Instance.GetItemCount(data);

                    icon.sprite = data.icon;
                    text.text = $"{invCount}/{cost.amount}";

                    text.color = invCount >= cost.amount ? Color.green : Color.red;
                }
                else
                {
                    Destroy(go);
                }
            }
        }

        for (int i = 0; i < previewImages.Length; i++)
        {
            if (node.unlockPreviewIcons != null && i < node.unlockPreviewIcons.Count)
            {
                Sprite s = LoadSprite(node.unlockPreviewIcons[i]);
                if (s != null)
                {
                    previewImages[i].gameObject.SetActive(true);
                    previewImages[i].sprite = s;
                }
                else
                {
                    previewImages[i].gameObject.SetActive(false);
                }
            }
            else
            {
                previewImages[i].gameObject.SetActive(false);
            }
        }
        UpdateUIState(node);
    }

    private void UpdateUIState(TechnologyNode node)
    {
        bool researched = TechTreeManager.Instance.IsResearched(node.id);
        bool canResearch = TechTreeManager.Instance.CanResearch(node);
        bool hasResources = RefreshCostIcons(node);

        if (researched)
        {
            costHeaderLabel.text = "RESEARCHED";
            costScrollArea.SetActive(false); 
            researchButton.gameObject.SetActive(false); 
        }
        else
        {
            costHeaderLabel.text = "COST:";
            costScrollArea.SetActive(true);
            researchButton.gameObject.SetActive(true);

            if (!canResearch)
            {
                SetButtonState(Color.gray, false);
            }
            else if (hasResources)
            {
                SetButtonState(Color.green, true); 
            }
            else
            {
                SetButtonState(Color.red, false); 
            }
        }
    }

    private bool RefreshCostIcons(TechnologyNode node)
    {
        bool allMet = true;
        foreach (Transform child in costContainer) Destroy(child.gameObject);

        if (node.cost != null)
        {
            foreach (var cost in node.cost)
            {
                GameObject go = Instantiate(costPrefab, costContainer);
                var icon = go.GetComponentInChildren<Image>();
                var text = go.GetComponentInChildren<TextMeshProUGUI>();
                ResourceData data = Resources.Load<ResourceData>("Items/" + cost.resource);

                if (data != null)
                {
                    int invCount = PlayerInventory.Instance.GetItemCount(data);
                    icon.sprite = data.icon;
                    text.text = $"{invCount}/{cost.amount}";

                    if (invCount < cost.amount)
                    {
                        text.color = Color.red;
                        allMet = false;
                    }
                    else text.color = Color.green;
                }
            }
        }
        return allMet;
    }

    private void SetButtonState(Color col, bool interactable)
    {
        researchButton.image.color = col;
        researchButton.interactable = interactable;
    }

    public void OnResearchClick()
    {
        if (activeNode == null) return;

        foreach (var cost in activeNode.cost)
        {
            ResourceData data = Resources.Load<ResourceData>("Items/" + cost.resource);
            PlayerInventory.Instance.RemoveItem(data, cost.amount);
        }

        TechTreeManager.Instance.ResearchTechnology(activeNode);
        UpdateUIState(activeNode);
    }

    private bool CheckResources(TechnologyNode node)
    {
        if (node.cost == null) return true;
        foreach (var cost in node.cost)
        {
            ResourceData data = Resources.Load<ResourceData>("Items/" + cost.resource);
            if (PlayerInventory.Instance.GetItemCount(data) < cost.amount) return false;
        }
        return true;
    }



    private Sprite LoadSprite(string name)
    {
        ResourceData res = Resources.Load<ResourceData>("Items/" + name);
        if (res != null) return res.icon;
        return Resources.Load<Sprite>("Sprites/" + name);
    }

    public void Close() => panel.SetActive(false);
}
