using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class CraftingDetailsPanel : MonoBehaviour
{
    [Header("UI Elements")]
    public TextMeshProUGUI itemNameText;
    public Image itemIcon;
    public GameObject recipeSection;
    public Button craftButton;
    public Button craftX10Button;
    public TextMeshProUGUI outputCountText;

    [Header("Progress UI")]
    public Slider progressBar;
    public TextMeshProUGUI queueText;

    [Header("Recipe Visualization")]
    public GameObject costElementPrefab;
    public Transform ingredientsParent; 
    public TextMeshProUGUI craftTimeText;

    [Header("Button Settings")]
    public Color normalColor = Color.white;
    public Color errorColor = Color.red;

    private IBuildingRecipe selectedRecipe;
    private ResourceData selectedResource;

    public void DisplayItem(ResourceData resource)
    {

        if (resource == null) return;

        itemIcon.gameObject.SetActive(true);

        selectedResource = resource;
        itemNameText.text = resource.resourceName;
        itemIcon.sprite = resource.icon;

        selectedRecipe = FindRecipeFor(resource);

        if (selectedRecipe != null)
        {
            recipeSection.SetActive(true);
            if (outputCountText != null)
            {
                outputCountText.text = $"Output Count: {selectedRecipe.outputAmount}";
            }
            UpdateRecipeUI(selectedRecipe);


            bool isUnlocked = true;

            if (TechTreeManager.Instance == null)
            {
                TechTreeManager foundManager = Object.FindFirstObjectByType<TechTreeManager>(FindObjectsInactive.Include);

                if (foundManager != null)
                {
                    TechTreeManager.Instance = foundManager;
                }
            }

            if (!string.IsNullOrEmpty(selectedRecipe.techRequirementId))
            {
                if (TechTreeManager.Instance != null)
                {
                    isUnlocked = TechTreeManager.Instance.IsResearched(selectedRecipe.techRequirementId);
                }
                else
                {
                    isUnlocked = false;
                }
            }

            craftButton.interactable = isUnlocked;
            craftX10Button.interactable = isUnlocked;
        }
        else
        {
            recipeSection.SetActive(false);
            craftButton.interactable = false;
            craftX10Button.interactable = false;
        }
        UpdateButtons(selectedRecipe);
    }

    private IBuildingRecipe FindRecipeFor(ResourceData resource)
    {
        var smelting = Resources.LoadAll<SmeltingRecipeData>("Recipes");
        foreach (var r in smelting) if (r.outputItem == resource) return r;

        var assembly = Resources.LoadAll<AssemblyRecipeData>("Recipes");
        foreach (var r in assembly) if (r.outputItem == resource) return r;

        return null;
    }

    public void OnCraftClicked(int amount)
    {
        if (selectedRecipe != null)
        {
            if (amount == 10 && selectedRecipe.outputItem != null && selectedRecipe.outputItem.resourceName == "Iron Gear")
            {
                TutorialItemTracker.OnPressedCraftX10IronGear();
            }

            HandCraftingManager.Instance.AddToQueue(selectedRecipe, amount);
        }
    }

    private void OnEnable()
    {
        if (selectedResource != null)
        {
            DisplayItem(selectedResource);
        }
    }

    private void OnDisable()
    {
    }

    private void Update()
    {
        if (HandCraftingManager.Instance == null) return;

        if (progressBar != null)
        {
            progressBar.value = HandCraftingManager.Instance.GetProgress();
        }

        if (queueText != null)
        {
            int queueCount = HandCraftingManager.Instance.GetQueueCount();
            queueText.text = $"In Queue: {queueCount}";
        }
    }

    private void UpdateRecipeUI(IBuildingRecipe recipe)
    {
        foreach (Transform child in ingredientsParent)
        {
            Destroy(child.gameObject);
        }

        float time = 0;
        if (recipe is SmeltingRecipeData s) time = s.smeltingTime;
        else if (recipe is AssemblyRecipeData a) time = a.assemblyTime;
        craftTimeText.text = $"Time: {time:F1}s";

        CreateCostElement(recipe.primaryInput, recipe.primaryInputAmount);
        CreateCostElement(recipe.secondaryInput, recipe.secondaryInputAmount);

        if (recipe is AssemblyRecipeData assembly && assembly.tertiaryInput != null)
        {
            CreateCostElement(assembly.tertiaryInput, assembly.tertiaryInputAmount);
        }
    }

    private void CreateCostElement(ResourceData resource, int amount)
    {
        if (resource == null || amount <= 0) return;

        GameObject element = Instantiate(costElementPrefab, ingredientsParent);

        Image icon = element.GetComponentInChildren<Image>();
        TextMeshProUGUI text = element.GetComponentInChildren<TextMeshProUGUI>();

        if (icon != null) icon.sprite = resource.icon;
        if (text != null)
        {
            int playerHas = PlayerInventory.Instance.GetItemCount(resource);

            string colorTag = playerHas >= amount ? "<color=white>" : "<color=red>";
            text.text = $"{colorTag}{playerHas}/{amount}</color>";
        }
    }

    public void ClearDetails()
    {
        selectedResource = null;
        selectedRecipe = null;

        itemNameText.text = "Select item to craft";
        craftTimeText.text = "";
        if (outputCountText != null) outputCountText.text = "";

        itemIcon.gameObject.SetActive(false);
        recipeSection.SetActive(false);

        craftButton.interactable = false;
        craftX10Button.interactable = false;

        foreach (Transform child in ingredientsParent)
        {
            Destroy(child.gameObject);
        }
    }

    public void RefreshCurrentUI()
    {
        if (selectedResource != null)
        {
            DisplayItem(selectedResource);
        }
    }

    private void UpdateButtons(IBuildingRecipe recipe)
    {
        if (recipe == null) return;

        bool canAfford1 = CanAffordAmount(recipe, 1);
        bool canAfford10 = CanAffordAmount(recipe, 10);

        bool isUnlocked = true;
        if (!string.IsNullOrEmpty(recipe.techRequirementId) && TechTreeManager.Instance != null)
            isUnlocked = TechTreeManager.Instance.IsResearched(recipe.techRequirementId);

        craftButton.interactable = canAfford1 && isUnlocked;
        craftX10Button.interactable = canAfford10 && isUnlocked;

        craftButton.GetComponentInChildren<TextMeshProUGUI>().color = canAfford1 ? normalColor : errorColor;
        craftX10Button.GetComponentInChildren<TextMeshProUGUI>().color = canAfford10 ? normalColor : errorColor;
    }

    private bool CanAffordAmount(IBuildingRecipe r, int amount)
    {
        var inv = PlayerInventory.Instance;
        bool p = inv.GetItemCount(r.primaryInput) >= (r.primaryInputAmount * amount);
        bool s = r.secondaryInput == null || inv.GetItemCount(r.secondaryInput) >= (r.secondaryInputAmount * amount);

        bool t = true;
        if (r is AssemblyRecipeData assembly && assembly.tertiaryInput != null)
            t = inv.GetItemCount(assembly.tertiaryInput) >= (assembly.tertiaryInputAmount * amount);

        return p && s && t;
    }
}
