using UnityEngine;

[CreateAssetMenu(fileName = "NewRefineryRecipe", menuName = "Factory/Refinery Recipe")]
public class RefineryRecipeData : ScriptableObject, IBuildingRecipe
{
    [Header("Główne Ustawienia")]
    public string recipeName;
    public string techRequirementId;
    public float processTime = 3.0f;

    [Header("Składnik Przedmiotowy (Primary)")]
    public ResourceData inputItem;
    public int inputItemAmount;

    public ResourceData tetriaryinputItem;
    public int tetriaryinputItemAmount;

    public ResourceData tertiaryInput => tetriaryinputItem;
    public int tertiaryInputAmount => tetriaryinputItemAmount;

    [Header("Składnik Płynny (Secondary)")]
    public ResourceData fluidResource; 
    public int fluidAmount; 

    [Header("Wynik")]
    public ResourceData outputResource;
    public int outputResultAmount;


    string IBuildingRecipe.recipeName => recipeName;
    string IBuildingRecipe.techRequirementId => techRequirementId;

    ResourceData IBuildingRecipe.primaryInput => inputItem;
    int IBuildingRecipe.primaryInputAmount => inputItemAmount;

    ResourceData IBuildingRecipe.secondaryInput => fluidResource;
    int IBuildingRecipe.secondaryInputAmount => fluidAmount; 

    ResourceData IBuildingRecipe.outputItem => outputResource;
    int IBuildingRecipe.outputAmount => outputResultAmount;

    public float powerRequirement = 0f;
    float IBuildingRecipe.powerRequirement => powerRequirement;
}