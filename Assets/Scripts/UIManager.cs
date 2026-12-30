using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Display")]
    [SerializeField] private bool autoFullscreenOnStart = true;

    [Header("Global Font Override")]
    [SerializeField] private TMP_FontAsset globalFontOverride;
    [SerializeField] private bool includeInactiveTextInFontOverride = true;
    [SerializeField] private bool enablePeriodicFontOverrideRefresh = false;
    [SerializeField] private float fontOverrideRefreshInterval = 0.5f;

    private const int CompactCostTypesThreshold = 5;
    private const float CompactCostScaleMultiplier = 0.7f;

    [Header("Panele UI - Budynki")]
    public RecipeSelectionUI recipeSelectionPanel;
    public FurnaceStatusUI furnaceStatusPanel;
    public ProductionStatusUI productionStatusPanel;

    [Header("Panele UI - Storage")]
    public GameObject storageLimitPanel;
    public TMP_InputField limitInputField;

    [Header("Panele UI - System")]
    public GameObject inventoryPanel;
    public InventoryUI inventoryUI;
    public GameObject pauseMenuPanel;

    private StorageContainer currentStorage;
    private bool isInventoryOpen = false;
    private float nextFontOverrideRefreshTime;

    public GameObject costPanel;
    public GameObject costElementPrefab;
    public Transform costContainer;

    [Header("Technology Tree")]
    public GameObject technologyPanel;
    private bool isTechTreeOpen = false;

    [Header("Machine Selection UI")]
    public List<Image> machineButtonFrames;
    public Color activeFrameColor = Color.green;
    public Color inactiveFrameColor = new Color(0.2f, 0.2f, 0.2f);

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (autoFullscreenOnStart)
            {
                ApplyNativeFullscreen();
            }

            ApplyGlobalFontOverride();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyGlobalFontOverride();
    }

    public void ApplyGlobalFontOverride()
    {
        if (globalFontOverride == null)
        {
            return;
        }

        FindObjectsInactive includeInactive = includeInactiveTextInFontOverride
            ? FindObjectsInactive.Include
            : FindObjectsInactive.Exclude;

        TMP_Text[] textComponents = FindObjectsByType<TMP_Text>(includeInactive, FindObjectsSortMode.None);

        foreach (TMP_Text textComponent in textComponents)
        {
            if (textComponent == null || textComponent.font == globalFontOverride)
            {
                continue;
            }

            textComponent.font = globalFontOverride;
            textComponent.UpdateMeshPadding();
            textComponent.SetAllDirty();
        }
    }

    private void ApplyNativeFullscreen()
    {
        Resolution current = Screen.currentResolution;
        Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
        Screen.SetResolution(current.width, current.height, FullScreenMode.FullScreenWindow, current.refreshRate);
    }

    void Update()
    {
        RefreshGlobalFontOverrideIfNeeded();

        if (WinScreenUI.Instance != null && WinScreenUI.Instance.IsVisible)
        {
            return;
        }
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
        {
            if (EventSystem.current.currentSelectedGameObject.GetComponent<TMP_InputField>() != null)
            {
                return;
            }
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscapeLogic();
        }
        else if (Input.GetKeyDown(KeyCode.E))
        {
            HandleInventoryToggle();
        }
        else if (Input.GetKeyDown(KeyCode.T))
        {
            if (!isTechTreeOpen && IsAnyPanelOpen()) return;

            ToggleTechnologyTree();
        }
        if (HandCraftingManager.Instance == null || !HandCraftingManager.Instance.isActiveAndEnabled)
        {
            HandCraftingManager.UpdateCraftingBackground(Time.deltaTime);
        }
    }

    private void RefreshGlobalFontOverrideIfNeeded()
    {
        if (!enablePeriodicFontOverrideRefresh || globalFontOverride == null || fontOverrideRefreshInterval <= 0f)
        {
            return;
        }

        if (Time.unscaledTime < nextFontOverrideRefreshTime)
        {
            return;
        }

        nextFontOverrideRefreshTime = Time.unscaledTime + fontOverrideRefreshInterval;
        ApplyGlobalFontOverride();
    }

    private void CancelPlacementForUiOpen()
    {
        PlacementManager.Instance?.CancelPlacement();
    }
    public void ToggleTechnologyTree()
    {
        if (!isTechTreeOpen)
        {
            CancelPlacementForUiOpen();
            CloseAllUI();
            TechTreeManager mgr = ResolveTechTreeManager();
            if (mgr != null)
            {
                mgr.EnsureTreeInitialized();
            }
            else
            {
            }
        }

        isTechTreeOpen = !isTechTreeOpen;
        technologyPanel.SetActive(isTechTreeOpen);

        if (isTechTreeOpen)
        {
            StartCoroutine(VerifyTechTreeAfterOpen());
        }
        if (isTechTreeOpen)
        {
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }

    private System.Collections.IEnumerator VerifyTechTreeAfterOpen()
    {
        yield return new WaitForEndOfFrame();

        TechTreeManager mgr = ResolveTechTreeManager();
        if (technologyPanel != null && technologyPanel.activeSelf && mgr != null && mgr.contentTransform != null && mgr.contentTransform.childCount == 0)
        {
            mgr.EnsureTreeInitialized();
            Canvas.ForceUpdateCanvases();
        }
    }

    private TechTreeManager ResolveTechTreeManager()
    {
        TechTreeManager mgr = TechTreeManager.Instance;
        if (mgr != null) return mgr;

        mgr = TechTreeManager.EnsureInstanceFromPanel(technologyPanel);

        if (mgr != null)
        {
            TechTreeManager.Instance = mgr;
        }

        return mgr;
    }

    private void HandleEscapeLogic()
    {
        if (pauseMenuPanel != null && pauseMenuPanel.activeSelf)
        {
            PauseMenuUI pauseMenuUI = pauseMenuPanel.GetComponentInChildren<PauseMenuUI>(true);
            if (pauseMenuUI != null && pauseMenuUI.HandleEscapeInPauseMenu())
            {
                return;
            }

            ClosePauseMenu();
            return;
        }

        if (PipeNetworkUI.Instance != null && PipeNetworkUI.Instance.windowPanel.activeSelf)
        {
            PipeNetworkUI.Instance.CloseWindow();
            return;
        }
        if (TechDetailsUI.Instance != null && TechDetailsUI.Instance.panel.activeSelf)
        {
            TechDetailsUI.Instance.Close();
            return;
        }
        if (isTechTreeOpen)
        {
            ToggleTechnologyTree();
            return;
        }
        if (IsAnyPanelOpen())
        {
            CloseAllUI();
        }
        else
        {
            OpenPauseMenu();
        }
    }

    private void HandleInventoryToggle()
    {
        if (pauseMenuPanel != null && pauseMenuPanel.activeSelf) return;

        if (isInventoryOpen)
        {
            CloseInventory();
        }
        else if (!IsAnyPanelOpen())
        {
            OpenInventory();
        }
    }

    public void OpenPauseMenu()
    {
        if (pauseMenuPanel != null)
        {
            CancelPlacementForUiOpen();
            pauseMenuPanel.SetActive(true);
            Time.timeScale = 0f;
        }
    }

    public void ClosePauseMenu()
    {
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
            Time.timeScale = 1f;
        }
    }

    public void OpenInventory()
    {
        CancelPlacementForUiOpen();
        CloseAllUI();
        inventoryPanel.SetActive(true);
        isInventoryOpen = true;

        if (inventoryUI != null)
        {
            inventoryUI.SetupInventory();
        }
    }

    public void CloseInventory()
    {
        inventoryPanel.SetActive(false);
        isInventoryOpen = false;
    }

    public bool IsAnyPanelOpen()
    {
        return (recipeSelectionPanel != null && recipeSelectionPanel.gameObject.activeSelf) ||
               (furnaceStatusPanel != null && furnaceStatusPanel.gameObject.activeSelf) ||
               (productionStatusPanel != null && productionStatusPanel.gameObject.activeSelf) ||
               (storageLimitPanel != null && storageLimitPanel.activeSelf) ||
               (PipeNetworkUI.Instance != null && PipeNetworkUI.Instance.windowPanel.activeSelf) ||
               inventoryPanel.activeSelf ||
               isTechTreeOpen;
    }

    public void CloseAllUI()
    {
        if (recipeSelectionPanel != null) recipeSelectionPanel.gameObject.SetActive(false);
        if (furnaceStatusPanel != null) furnaceStatusPanel.gameObject.SetActive(false);
        if (productionStatusPanel != null) productionStatusPanel.gameObject.SetActive(false);
        CloseStorageLimitUI();
        CloseInventory();
        if (pauseMenuPanel != null && !pauseMenuPanel.activeSelf)
        {
            Time.timeScale = 1f;
        }
    }

    public void CloseStorageLimitUI()
    {
        if (storageLimitPanel != null)
        {
            storageLimitPanel.SetActive(false);
        }
        currentStorage = null;
    }

    public void OpenRecipeSelection(GridObject building, List<IBuildingRecipe> availableRecipes)
    {
        CancelPlacementForUiOpen();
        CloseAllUI();
        if (recipeSelectionPanel != null)
        {
            recipeSelectionPanel.ShowRecipes(building, availableRecipes);
        }
    }

    public void OpenFurnaceStatus(FurnaceBuilding furnace)
    {
        CancelPlacementForUiOpen();
        CloseAllUI();
        if (furnaceStatusPanel != null)
        {
            furnaceStatusPanel.ShowStatus(furnace);
        }
    }

    public void OpenStatusWindow(IProductionBuilding building)
    {
        CancelPlacementForUiOpen();
        CloseAllUI();
        productionStatusPanel.ShowStatus(building);
    }

    public void OpenStorageLimitUI(StorageContainer storage)
    {
        CancelPlacementForUiOpen();
        CloseAllUI();
        currentStorage = storage;
        if (storageLimitPanel != null)
        {
            storageLimitPanel.SetActive(true);
            if (limitInputField != null && currentStorage != null)
            {
                limitInputField.text = currentStorage.itemLimit.ToString();
            }
        }
    }

    public List<SmeltingRecipeData> GetAllSmeltingRecipes()
    {
        return Resources.LoadAll<SmeltingRecipeData>("Recipes").ToList();
    }

    public List<AssemblyRecipeData> GetAllAssemblyRecipes()
    {
        return Resources.LoadAll<AssemblyRecipeData>("Recipes").ToList();
    }

    public List<RefineryRecipeData> GetAllRefineryRecipes()
    {
        return Resources.LoadAll<RefineryRecipeData>("Recipes").ToList();
    }

    public List<IBuildingRecipe> GetRecipesForBuilding(GridObject building)
    {
        if (building is FurnaceBuilding)
        {
            return GetAllSmeltingRecipes().Cast<IBuildingRecipe>().ToList();
        }
        else if (building is AssemblerBuilding)
        {
            return GetAllAssemblyRecipes().Cast<IBuildingRecipe>().ToList();
        }
        else if (building is RefineryBuilding)
        {
            return GetAllRefineryRecipes().Cast<IBuildingRecipe>().ToList();
        }
        return new List<IBuildingRecipe>();
    }

    public void ConfirmNewLimit()
    {
        if (currentStorage == null || limitInputField == null)
        {
            CloseStorageLimitUI();
            return;
        }

        if (int.TryParse(limitInputField.text, out int newLimit))
        {
            currentStorage.SetLimit(Mathf.Max(0, newLimit));
        }
        CloseStorageLimitUI();
    }

    public void UpdateCostDisplay(GridObject selectedBuilding)
    {
        if (selectedBuilding == null)
        {
            costPanel.SetActive(false);
            return;
        }

        if (selectedBuilding.constructionCost == null || selectedBuilding.constructionCost.Count == 0)
        {
            costPanel.SetActive(false);
            return;
        }

        if (costPanel != null) costPanel.SetActive(true);
        foreach (Transform child in costContainer) Destroy(child.gameObject);

        int costTypesCount = selectedBuilding.constructionCost == null
            ? 0
            : selectedBuilding.constructionCost.Count(cost => cost.resource != null && cost.amount > 0);

        foreach (var cost in selectedBuilding.constructionCost)
        {
            if (cost.resource == null || cost.amount <= 0) continue;

            GameObject go = Instantiate(costElementPrefab, costContainer);
            var icon = go.GetComponentInChildren<Image>();
            var text = go.GetComponentInChildren<TextMeshProUGUI>();

            int invCount = PlayerInventory.Instance.GetItemCount(cost.resource);

            icon.sprite = cost.resource.icon;
            text.text = $"{invCount}/{cost.amount}";
            ApplyCompactCostScaleIfNeeded(go.transform, costTypesCount);
            text.color = invCount >= cost.amount ? Color.green : Color.red;
        }
    }

    public void UpdateCostDisplayFromCosts(Dictionary<ResourceData, int> costs)
    {
        if (costs == null || costs.Count == 0)
        {
            costPanel.SetActive(false);
            return;
        }

        if (costPanel != null) costPanel.SetActive(true);
        foreach (Transform child in costContainer) Destroy(child.gameObject);

        int costTypesCount = costs.Count(kv => kv.Key != null && kv.Value > 0);

        foreach (var kv in costs)
        {
            ResourceData resource = kv.Key;
            int amount = kv.Value;
            if (resource == null || amount <= 0) continue;

            GameObject go = Instantiate(costElementPrefab, costContainer);
            var icon = go.GetComponentInChildren<Image>();
            var text = go.GetComponentInChildren<TextMeshProUGUI>();

            int invCount = PlayerInventory.Instance.GetItemCount(resource);

            icon.sprite = resource.icon;
            text.text = $"{invCount}/{amount}";
            ApplyCompactCostScaleIfNeeded(go.transform, costTypesCount);
            text.color = invCount >= amount ? Color.green : Color.red;
        }
    }

    private void ApplyCompactCostScaleIfNeeded(Transform elementTransform, int costTypesCount)
    {
        if (elementTransform == null) return;
        if (costTypesCount <= CompactCostTypesThreshold) return;

        elementTransform.localScale *= CompactCostScaleMultiplier;
    }

    public void UpdateMachineSelection(int selectedIndex)
    {
        if (machineButtonFrames == null || machineButtonFrames.Count == 0) return;

        for (int i = 0; i < machineButtonFrames.Count; i++)
        {
            Image frame = machineButtonFrames[i];
            if (frame == null)
            {
                continue;
            }

            if (i == selectedIndex)
            {
                frame.gameObject.SetActive(true);
                frame.color = activeFrameColor;
            }
            else
            {
                frame.color = inactiveFrameColor;
            }
        }
    }
}
