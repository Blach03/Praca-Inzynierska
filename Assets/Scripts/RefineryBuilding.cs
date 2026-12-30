using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.EventSystems;

public class RefineryBuilding : GridObject, IProductionBuilding, IMachineWorkStateProvider 
{
    public IBuildingRecipe GetCurrentRecipe() => currentRecipe;
    
    public int GetInputCount(int slotIndex) {
        if (slotIndex == 0) return currentItemInput;
        if (slotIndex == 1) return Mathf.FloorToInt(currentFluidAmount); 
        if (slotIndex == 2) return currentTertiaryItemInput;
        return 0;
    }
    public float GetProgressTimer() => timer;
    public int GetCurrentOutputAmount() => currentOutputAmount;
    [Header("Receptura")]
    public RefineryRecipeData currentRecipe;
    public Direction outputDirection = Direction.Right;
    public enum Direction { Right, Down, Left, Up }

    [Header("Wizualizacja")]
    public GameObject outputIndicatorObject;
    public SpriteRenderer recipeIconRenderer;

    [Header("Animacja Rafinerii")]
    public SpriteRenderer refinerySpriteRenderer;
    private Sprite[] refineryAnimFrames;
    private int currentAnimFrame = 0;
    private float animTimer = 0f;
    private float animFrameRate = 0.1f;

    [Header("Ekwipunek")]
    public float currentFluidAmount = 0f;
    public int currentItemInput = 0;
    public int currentTertiaryItemInput = 0;
    public int currentOutputAmount = 0;
    
    public int inputCapacity = 30;
    public float fluidCapacity = 99f;
    public int outputCapacity = 20;

    int IProductionBuilding.inputCapacity => inputCapacity;
    int IProductionBuilding.outputCapacity => outputCapacity;

    [Header("Parametry Techniczne")]
    public float outputSpeed = 3.0f;
    public float timer;
    private bool isProcessing = false;

    public bool IsMachineWorking => isProcessing;

    public override void Awake()
    {
        base.Awake();
        size = new Vector2Int(3, 3);
        objectType = GridObjectType.Building;
    }

    void Start()
    {
        UpdateRecipeIcon();
        RotateBuilding(outputDirection);
        NotifyNeighboringPipes();

        refineryAnimFrames = Resources.LoadAll<Sprite>("RefAnim");
        if (refinerySpriteRenderer == null)
        {
            refinerySpriteRenderer = GetComponent<SpriteRenderer>();
        }
        if (refineryAnimFrames != null && refineryAnimFrames.Length > 0 && refinerySpriteRenderer != null)
        {
            refinerySpriteRenderer.sprite = refineryAnimFrames[0];
        }

    }

    void Update()
    {
        if (currentRecipe == null) return;

        TryConsumeFluidFromNetwork();
        TryConsumeItemsFromWorld();

        bool readyToWork = CanStartProduction();

        if (currentRecipe.powerRequirement > 0 && (isProcessing || readyToWork))
        {
            PowerManager.Instance.RegisterConsumption(currentRecipe.powerRequirement);
        }

        if (refineryAnimFrames != null && refineryAnimFrames.Length > 0 && refinerySpriteRenderer != null)
        {
            if (isProcessing)
            {
                animTimer += Time.deltaTime;
                if (animTimer >= animFrameRate)
                {
                    animTimer = 0f;
                    currentAnimFrame = (currentAnimFrame + 1) % refineryAnimFrames.Length;
                    refinerySpriteRenderer.sprite = refineryAnimFrames[currentAnimFrame];
                }
            }
            else
            {
                currentAnimFrame = 0;
                animTimer = 0f;
                refinerySpriteRenderer.sprite = refineryAnimFrames[0];
            }
        }


        if (!isProcessing)
        {
            if (readyToWork)
            {
                if (currentRecipe.powerRequirement <= 0 || PowerManager.Instance.HasEnoughPower())
                {
                    StartProduction();

                    if (isProcessing && currentRecipe.powerRequirement > 0)
                    {
                        PowerManager.Instance.RegisterConsumption(currentRecipe.powerRequirement);
                    }
                }
            }
        }

        if (isProcessing)
        {
            timer -= Time.deltaTime;
            if (timer <= 0) FinishProduction();
        }

        if (currentOutputAmount > 0)
        {
            if (currentRecipe.outputResource.isFluid)
            {
                TryPushFluidToOutputNetwork();
            }
            else
            {
                TrySpitOutItem();
            }
        }
    }

    private void TryPushFluidToOutputNetwork()
    {
        if (currentOutputAmount < 1) return;

        List<PipeBuilding> outputPipes = GetPipesAtDirection(outputDirection);

        foreach (var pipe in outputPipes)
        {
            if (pipe.CurrentNetwork != null)
            {
                PipeNetwork net = pipe.CurrentNetwork;

                float spaceAvailable = net.MaxCapacity - net.storedFluid;
                if (spaceAvailable < 1.0f) continue;

                if (net.FluidType == null)
                    net.FluidType = currentRecipe.outputResource;

                if (net.FluidType == currentRecipe.outputResource)
                {
                    net.AddFluid(1.0f);
                    currentOutputAmount -= 1; 

                    if (currentOutputAmount < 1) break;
                }
            }
        }
    }

    private List<PipeBuilding> GetPipesAtDirection(Direction dir)
    {
        List<PipeBuilding> foundPipes = new List<PipeBuilding>();

        for (int i = 0; i < 3; i++)
        {
            Vector2Int checkPos = Vector2Int.zero;
            switch (dir)
            {
                case Direction.Right: checkPos = occupiedPosition + new Vector2Int(3, i); break;
                case Direction.Down: checkPos = occupiedPosition + new Vector2Int(i, -1); break;
                case Direction.Left: checkPos = occupiedPosition + new Vector2Int(-1, i); break;
                case Direction.Up: checkPos = occupiedPosition + new Vector2Int(i, 3); break;
            }

            var pipe = GridManager.Instance.GetGridObjects(checkPos)?.OfType<PipeBuilding>().FirstOrDefault();
            if (pipe != null) foundPipes.Add(pipe);
        }
        return foundPipes;
    }

    private void NotifyNeighboringPipes()
    {
        if (GridManager.Instance == null) return;

        for (int x = -1; x <= size.x; x++)
        {
            for (int y = -1; y <= size.y; y++)
            {
                if (x >= 0 && x < size.x && y >= 0 && y < size.y) continue;

                Vector2Int neighborPos = occupiedPosition + new Vector2Int(x, y);
                var pipe = GridManager.Instance.GetGridObjects(neighborPos)?.OfType<PipeBuilding>().FirstOrDefault();
                if (pipe != null)
                {
                    pipe.UpdatePipeVisuals();
                    pipe.RefreshNetwork();
                }
            }
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (!gameObject.scene.isLoaded) return;
        NotifyNeighboringPipes();
    }

    private void TryConsumeFluidFromNetwork()
    {
        if (currentFluidAmount >= fluidCapacity) return;

        for (int x = -1; x <= size.x; x++)
        {
            for (int y = -1; y <= size.y; y++)
            {
                if (x >= 0 && x < size.x && y >= 0 && y < size.y) continue;

                Vector2Int neighborPos = occupiedPosition + new Vector2Int(x, y);
                var pipe = GridManager.Instance.GetGridObjects(neighborPos)?.OfType<PipeBuilding>().FirstOrDefault();

                if (pipe != null && pipe.CurrentNetwork != null && pipe.CurrentNetwork.storedFluid > 0)
                {
                    if (pipe.CurrentNetwork.FluidType != currentRecipe.fluidResource) continue;

                    float space = fluidCapacity - currentFluidAmount;
                    float toTake = Mathf.Min(space, pipe.CurrentNetwork.storedFluid, 10f * Time.deltaTime);
                    
                    if (pipe.CurrentNetwork.RequestFluid(toTake))
                    {
                        currentFluidAmount += toTake;
                        return; 
                    }
                }
            }
        }
    }

    private bool CanStartProduction()
    {
         bool hasTertiary = currentRecipe.tertiaryInput != null;

        return currentFluidAmount >= currentRecipe.fluidAmount &&
               currentItemInput >= currentRecipe.inputItemAmount &&
             (!hasTertiary || currentTertiaryItemInput >= currentRecipe.tertiaryInputAmount) &&
               currentOutputAmount + currentRecipe.outputResultAmount <= outputCapacity;
    }

    private void StartProduction()
    {
        currentFluidAmount -= currentRecipe.fluidAmount;
        currentItemInput -= currentRecipe.inputItemAmount;
        if (currentRecipe.tertiaryInput != null)
        {
            currentTertiaryItemInput -= currentRecipe.tertiaryInputAmount;
        }
        timer = currentRecipe.processTime;
        isProcessing = true;
    }

    private void FinishProduction()
    {
        isProcessing = false;
        currentOutputAmount += currentRecipe.outputResultAmount;
    }

    private void TryConsumeItemsFromWorld()
    {
        bool needsPrimary = currentItemInput < inputCapacity;
        bool needsTertiary = currentRecipe != null && currentRecipe.tertiaryInput != null && currentTertiaryItemInput < inputCapacity;
        if (!needsPrimary && !needsTertiary) return;
        if (GridManager.Instance == null || currentRecipe == null) return;

        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                Vector2Int tilePos = occupiedPosition + new Vector2Int(x, y);

                Item item = GridManager.Instance.GetItemAtGridSpot(tilePos);
                if (item == null || item.isBeingMoved)
                {
                    continue;
                }

                ResourceData itemData = item.itemData;
                if (itemData == currentRecipe.inputItem && currentItemInput < inputCapacity)
                {
                    currentItemInput++;
                    Destroy(item.gameObject);
                    needsPrimary = currentItemInput < inputCapacity;
                    needsTertiary = currentRecipe.tertiaryInput != null && currentTertiaryItemInput < inputCapacity;
                    if (!needsPrimary && !needsTertiary) return;
                    continue;
                }

                if (currentRecipe.tertiaryInput != null && itemData == currentRecipe.tertiaryInput && currentTertiaryItemInput < inputCapacity)
                {
                    currentTertiaryItemInput++;
                    Destroy(item.gameObject);
                    needsPrimary = currentItemInput < inputCapacity;
                    needsTertiary = currentTertiaryItemInput < inputCapacity;
                    if (!needsPrimary && !needsTertiary) return;
                }
            }
        }
    }

    private void TrySpitOutItem()
    {
        Vector2Int outGridPos = GetOutputGridPosition();
        Vector3 outWorldPos = GridManager.Instance.GridToWorld(outGridPos);

        if (IsOutputBlocked(outWorldPos)) return;

        currentOutputAmount--;
        Item newObj = Instantiate(currentRecipe.outputResource.itemPrefab, transform.position, Quaternion.identity, transform.parent);
        newObj.Initialize(currentRecipe.outputResource);
        newObj.SetTargetPosition(outWorldPos, outputSpeed);
    }


    public void OnMouseDown()
    {
        if (EventSystem.current.IsPointerOverGameObject()) return;

        if (currentRecipe == null)
        {
            var recipes = Resources.LoadAll<RefineryRecipeData>("Recipes/Refinery").Cast<IBuildingRecipe>().ToList();
            UIManager.Instance.OpenRecipeSelection(this, recipes);
        }
        else
        {
            UIManager.Instance.OpenStatusWindow(this); 
        }
    }

    public void SetRecipe(RefineryRecipeData recipe)
    {
        TryTransferStoredItemsToPlayerInventory();

        currentRecipe = recipe;
        currentItemInput = 0;
        currentTertiaryItemInput = 0;
        currentOutputAmount = 0;
        currentFluidAmount = 0;
        isProcessing = false;
        UpdateRecipeIcon();
    }

    public void TryTransferStoredItemsToPlayerInventory()
    {
        if (PlayerInventory.Instance == null || currentRecipe == null)
        {
            return;
        }

        TransferToPlayerInventory(currentRecipe.inputItem, currentItemInput);
        TransferToPlayerInventory(currentRecipe.tertiaryInput, currentTertiaryItemInput);

        if (currentRecipe.outputResource != null && !currentRecipe.outputResource.isFluid)
        {
            TransferToPlayerInventory(currentRecipe.outputResource, currentOutputAmount);
        }

        currentItemInput = 0;
        currentTertiaryItemInput = 0;
        currentOutputAmount = 0;
        currentFluidAmount = 0f;
        isProcessing = false;
        timer = 0f;
    }

    private static void TransferToPlayerInventory(ResourceData resource, int amount)
    {
        if (resource == null || amount <= 0 || PlayerInventory.Instance == null)
        {
            return;
        }

        PlayerInventory.Instance.AddItem(resource, amount);
    }

    private void UpdateRecipeIcon()
    {
        if (recipeIconRenderer == null) return;
        recipeIconRenderer.sprite = currentRecipe?.outputResource?.icon;
        recipeIconRenderer.enabled = currentRecipe != null;
    }

    public void RotateBuilding(Direction newDirection)
    {
        outputDirection = newDirection;

        if (outputIndicatorObject != null)
        {
            outputIndicatorObject.SetActive(true);
            SpriteRenderer sr = outputIndicatorObject.GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = true;

            float baseDistance = 1.1f; 
            float targetRotationZ = 0f;

            switch (outputDirection)
            {
                case Direction.Right:
                    outputIndicatorObject.transform.localPosition = new Vector3(baseDistance, 0, 0f);
                    targetRotationZ = 270f;
                    break;
                case Direction.Down:
                    outputIndicatorObject.transform.localPosition = new Vector3(0, -baseDistance, 0f);
                    targetRotationZ = 180f;
                    break;
                case Direction.Left:
                    outputIndicatorObject.transform.localPosition = new Vector3(-baseDistance, 0, 0f);
                    targetRotationZ = 90f;
                    break;
                case Direction.Up:
                    outputIndicatorObject.transform.localPosition = new Vector3(0, baseDistance, 0f);
                    targetRotationZ = 0f;
                    break;
            }

            outputIndicatorObject.transform.localRotation = Quaternion.Euler(0, 0, targetRotationZ);
        }
    }

    private Vector2Int GetInputGridPosition()
    {
        switch (outputDirection)
        {
            case Direction.Right: return occupiedPosition + new Vector2Int(-1, 1);
            case Direction.Down:  return occupiedPosition + new Vector2Int(1, 3);
            case Direction.Left:  return occupiedPosition + new Vector2Int(3, 1);
            case Direction.Up:    return occupiedPosition + new Vector2Int(1, -1);
            default: return occupiedPosition;
        }
    }

    private Vector2Int GetOutputGridPosition()
    {
        switch (outputDirection)
        {
            case Direction.Right: return occupiedPosition + new Vector2Int(3, 1);
            case Direction.Down:  return occupiedPosition + new Vector2Int(1, -1);
            case Direction.Left:  return occupiedPosition + new Vector2Int(-1, 1);
            case Direction.Up:    return occupiedPosition + new Vector2Int(1, 3);
            default: return occupiedPosition;
        }
    }

    private bool IsOutputBlocked(Vector3 pos)
    {
        if (GridManager.Instance == null) return false;

        Vector2Int outputGridPosition = GridManager.Instance.WorldToGrid(pos);
        return GridManager.Instance.IsGridSpotReserved(outputGridPosition) ||
               GridManager.Instance.IsGridSpotOccupied(outputGridPosition);
    }

    private void OnDrawGizmos()
    {
        if (!Application.isPlaying || GridManager.Instance == null) return;

        Gizmos.color = Color.blue;
        Vector3 inputWorld = GridManager.Instance.GridToWorld(GetInputGridPosition()) + new Vector3(0.5f, 0.5f, 0);
        Gizmos.DrawWireCube(inputWorld, Vector3.one * 0.8f);

        Gizmos.color = Color.red;
        Vector3 outputWorld = GridManager.Instance.GridToWorld(GetOutputGridPosition()) + new Vector3(0.5f, 0.5f, 0);
        Gizmos.DrawWireCube(outputWorld, Vector3.one * 0.8f);
    }

    [System.Serializable]
    public class BuildingSaveData
    {
        public int outputDirection;
        public string activeRecipeName;
        public float fluidAmount;
        public int itemInput;
        public int tertiaryInput;
        public int outputAmount;
        public float currentTimer;
        public bool processing;
    }

    public override string GetSerializedData()
    {
        BuildingSaveData data = new BuildingSaveData();
        data.outputDirection = (int)outputDirection;
        data.activeRecipeName = currentRecipe != null ? currentRecipe.name : string.Empty;
        data.fluidAmount = currentFluidAmount;
        data.itemInput = currentItemInput;
        data.tertiaryInput = currentTertiaryItemInput;
        data.outputAmount = currentOutputAmount;
        data.currentTimer = timer;
        data.processing = isProcessing;

        return JsonUtility.ToJson(data);
    }

    public override void LoadComponentData(string json)
    {
        if (string.IsNullOrEmpty(json)) return;

        BuildingSaveData data = JsonUtility.FromJson<BuildingSaveData>(json);

        outputDirection = (Direction)data.outputDirection;
        RotateBuilding(outputDirection);

        if (!string.IsNullOrEmpty(data.activeRecipeName))
        {
            RefineryRecipeData loadedRecipe = Resources.Load<RefineryRecipeData>("Recipes/Refinery/" + data.activeRecipeName);
            if (loadedRecipe != null)
            {
                SetRecipe(loadedRecipe);

                currentFluidAmount = data.fluidAmount;
                currentItemInput = data.itemInput;
                currentTertiaryItemInput = data.tertiaryInput;
                currentOutputAmount = data.outputAmount;
                timer = data.currentTimer;
                isProcessing = data.processing;
            }
            else
            {
            }
        }
    }
}
