using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using System.Collections.Generic;

public class ProductionStatusUI : MonoBehaviour
{
    [Header("Wejście Surowca A (Primary)")]
    public Image primaryInputIcon;
    public TMP_Text primaryInputCountText;

    [Header("Wejście Surowca B (Secondary)")]
    public Image secondaryInputIcon;
    public TMP_Text secondaryInputCountText;

    [Header("Wejście Surowca C (Tertiary)")]
    public Image tertiaryInputIcon;
    public TMP_Text tertiaryInputCountText;

    [Header("Wyjście Produktu")]
    public Image outputItemIcon;
    public TMP_Text outputItemCountText;

    [Header("Status i Kontrola")]
    public Slider productionProgressBar; 
    public Button changeRecipeButton;

    private IProductionBuilding currentBuilding;
    private readonly Color RequiredColor = Color.white;
    private readonly Color NotEnoughColor = Color.red;

    [Header("Launch Logic")]
    public Button launchButton;

    public void ShowStatus(IProductionBuilding building)
    {
        currentBuilding = building;
        bool isSilo = building is RocketSiloBuilding;

        changeRecipeButton.gameObject.SetActive(!isSilo); 
        if (launchButton != null)
        {
            launchButton.gameObject.SetActive(isSilo);
            launchButton.onClick.RemoveAllListeners();
            launchButton.onClick.AddListener(() => {
                (building as RocketSiloBuilding).Launch();
            });
        }

        changeRecipeButton.onClick.RemoveAllListeners();
        changeRecipeButton.onClick.AddListener(OnSwitchRecipeClicked);

        IBuildingRecipe recipe = building.GetCurrentRecipe();
        SetupRecipeData(recipe);

        gameObject.SetActive(true);
        UpdateUI();
    }

    private void SetupRecipeData(IBuildingRecipe recipe)
    {
        if (recipe == null) return;

        SetupInputIcon(primaryInputIcon, recipe.primaryInput);
        
        bool hasSecondary = recipe.secondaryInput != null;
        secondaryInputIcon.gameObject.SetActive(hasSecondary);
        secondaryInputCountText.gameObject.SetActive(hasSecondary);
        if(hasSecondary) SetupInputIcon(secondaryInputIcon, recipe.secondaryInput);

        bool hasTertiary = false;
        int tertiaryRequiredAmount = 0;
        if (recipe is AssemblyRecipeData assemblyRecipe && assemblyRecipe.tertiaryInput != null)
        {
            SetupInputIcon(tertiaryInputIcon, assemblyRecipe.tertiaryInput);
            hasTertiary = true;
            tertiaryRequiredAmount = assemblyRecipe.tertiaryInputAmount;
        }
        else if (recipe is RefineryRecipeData refineryRecipe && refineryRecipe.tertiaryInput != null)
        {
            SetupInputIcon(tertiaryInputIcon, refineryRecipe.tertiaryInput);
            hasTertiary = true;
            tertiaryRequiredAmount = refineryRecipe.tertiaryInputAmount;
        }
        
        tertiaryInputIcon.gameObject.SetActive(hasTertiary);
        tertiaryInputCountText.gameObject.SetActive(hasTertiary);
        if (hasTertiary)
        {
            tertiaryInputCountText.text = $"0 / {tertiaryRequiredAmount}";
        }

        if (recipe.outputItem != null)
        {
            outputItemIcon.sprite = recipe.outputItem.icon;
            outputItemIcon.color = Color.white;
        }

        if (recipe is AssemblyRecipeData ard) productionProgressBar.maxValue = ard.assemblyTime;
        else if (recipe is RefineryRecipeData rrd) productionProgressBar.maxValue = rrd.processTime;
        else if (recipe is SmeltingRecipeData srd) productionProgressBar.maxValue = srd.smeltingTime;
    }

    private void UpdateUI()
    {
        if (currentBuilding == null) return;
        IBuildingRecipe recipe = currentBuilding.GetCurrentRecipe();
        if (recipe == null) { gameObject.SetActive(false); return; }

        int curA = currentBuilding.GetInputCount(0);
        int curB = currentBuilding.GetInputCount(1);
        int curC = currentBuilding.GetInputCount(2);
        int curOut = currentBuilding.GetCurrentOutputAmount();
        float timer = currentBuilding.GetProgressTimer();

        UpdateInputSlot(curA, recipe.primaryInputAmount, currentBuilding.inputCapacity, primaryInputCountText);

        if (recipe.secondaryInput != null)
            UpdateInputSlot(curB, recipe.secondaryInputAmount, currentBuilding.inputCapacity, secondaryInputCountText);

        if (recipe is AssemblyRecipeData ard && ard.tertiaryInput != null)
            UpdateInputSlot(curC, ard.tertiaryInputAmount, currentBuilding.inputCapacity, tertiaryInputCountText);
        else if (recipe is RefineryRecipeData rrd && rrd.tertiaryInput != null)
            UpdateInputSlot(curC, rrd.tertiaryInputAmount, currentBuilding.inputCapacity, tertiaryInputCountText);

        outputItemCountText.text = $"{curOut} / {currentBuilding.outputCapacity}";
        outputItemCountText.color = curOut >= currentBuilding.outputCapacity ? NotEnoughColor : RequiredColor;

        productionProgressBar.value = productionProgressBar.maxValue - timer;

        if (currentBuilding is RocketSiloBuilding silo && launchButton != null)
        {
            launchButton.interactable = silo.GetCurrentOutputAmount() >= 1;
        }
    }

    private void OnSwitchRecipeClicked()
    {
        UIManager.Instance.OpenRecipeSelection((GridObject)currentBuilding, UIManager.Instance.GetRecipesForBuilding((GridObject)currentBuilding));
    }

    private IBuildingRecipe GetRecipeFromBuilding(GridObject building)
    {
        if (building is AssemblerBuilding assembler) return assembler.GetCurrentRecipe();
        if (building is RefineryBuilding refinery) return refinery.currentRecipe;
        return null;
    }

    private void SetupInputIcon(Image icon, ResourceData resource)
    {
        if (resource != null && resource.icon != null)
        {
            icon.sprite = resource.icon;
            icon.color = Color.white;
        }
        else
        {
            icon.sprite = null;
        }
    }

    void Update()
    {
        if (gameObject.activeSelf && currentBuilding != null)
        {
            UpdateUI();
        }
    }


    private void UpdateInputSlot(int currentAmount, int requiredAmount, int capacity, TMP_Text textComponent)
    {
        textComponent.text = $"{currentAmount} / {requiredAmount}";
        textComponent.color = (currentAmount < requiredAmount || currentAmount >= capacity) ? NotEnoughColor : RequiredColor;
    }

}