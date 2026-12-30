using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

public class RecipeSelectionUI : MonoBehaviour
{

    [Tooltip("Kontener, do kt�rego b�d� dodawane przyciski receptur.")]
    public Transform recipeGridContainer;

    [Tooltip("Prefab przycisku, kt�ry ma by� instancjonowany dla ka�dej receptury.")]
    public GameObject recipeButtonPrefab;

    public RecipeTooltipUI recipeTooltip;

    private GridObject currentBuilding;


    public void ShowRecipes(GridObject building, List<IBuildingRecipe> recipes)
    {
        currentBuilding = building;

        foreach (Transform child in recipeGridContainer)
        {
            Destroy(child.gameObject);
        }

        var tree = TechTreeManager.Instance;

        List<IBuildingRecipe> unlockedRecipes = recipes.Where(r =>
        {
            if (string.IsNullOrEmpty(r.techRequirementId)) return true;

            return tree != null && tree.IsResearched(r.techRequirementId);
        }).ToList();

        if (unlockedRecipes.Count == 0)
        {
            return;
        }


        if (recipeTooltip != null)
        {
            recipeTooltip.Hide();
        }

        if (recipes == null || recipes.Count == 0)
        {
            return;
        }

        foreach (var recipe in unlockedRecipes)
        {
            ResourceData outputResource = GetOutputResourceFromRecipe(recipe);
            if (outputResource == null || outputResource.icon == null) continue;

            GameObject buttonGO = Instantiate(recipeButtonPrefab, recipeGridContainer);
            Button button = buttonGO.GetComponent<Button>();

            if (button != null)
            {
                button.onClick.AddListener(() => OnRecipeSelected(recipe));

                UpdateRecipeButtonIcon(buttonGO, outputResource);

                if (recipeTooltip != null)
                {
                    RecipeButtonHover hoverHandler = buttonGO.AddComponent<RecipeButtonHover>();
                    hoverHandler.Initialize(recipe, recipeTooltip);
                }
            }
        }

        gameObject.SetActive(true);
    }

    private ResourceData GetOutputResourceFromRecipe(IBuildingRecipe recipe)
    {
        if (recipe is SmeltingRecipeData smeltingRecipe) return smeltingRecipe.outputItem;
        if (recipe is AssemblyRecipeData assemblyRecipe) return assemblyRecipe.outputItem;
        
        if (recipe is RefineryRecipeData refinery) 
        {
            return refinery.outputResource; 
        }
        return null;
    }

    private void UpdateRecipeButtonIcon(GameObject buttonGO, ResourceData outputResource)
    {
        Image buttonImage = buttonGO.GetComponent<Image>();

        if (buttonImage != null && outputResource.icon != null)
        {
            buttonImage.sprite = outputResource.icon;
            buttonImage.color = Color.white;
        }
    }


    private void OnRecipeSelected(IBuildingRecipe selectedRecipe)
    {
        UIManager.Instance.CloseAllUI();

        if (currentBuilding is FurnaceBuilding furnace && selectedRecipe is SmeltingRecipeData smeltingRecipe)
        {
            furnace.SetRecipe(smeltingRecipe);
            UIManager.Instance.OpenFurnaceStatus(furnace);
        }
        else if (currentBuilding is IProductionBuilding productionBuilding)
        {
            if (currentBuilding is AssemblerBuilding assembler && selectedRecipe is AssemblyRecipeData assemblyRecipe)
            {
                assembler.SetRecipe(assemblyRecipe);
            }
            else if (currentBuilding is RefineryBuilding refinery && selectedRecipe is RefineryRecipeData refineryRecipe)
            {
                refinery.SetRecipe(refineryRecipe);
            }

            UIManager.Instance.OpenStatusWindow(productionBuilding);
        }

        if (recipeTooltip != null) recipeTooltip.Hide();
    }

    private void OnDisable()
    {
        if (recipeTooltip != null)
        {
            recipeTooltip.Hide();
        }
    }
}
