using UnityEngine;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using System.Linq;

public class StorageContainer : GridObject
{
    [Header("Ustawienia Magazynu")]
    public float checkInterval = 0.5f;
    private float checkTimer;

    [Header("Limit i Stan")]
    public int itemLimit = 100;
    private ResourceData trackedResource = null;

    public override void Awake()
    {
        base.Awake();

        objectType = GridObjectType.Building;
        isBlockingPlacement = true;
        size = new Vector2Int(1, 1);
    }

    void Start()
    {
        checkTimer = checkInterval;
    }

    void Update()
    {
        checkTimer -= Time.deltaTime;
        if (checkTimer <= 0f)
        {
            TryCollectItemFromWorld();
            checkTimer = checkInterval;
        }
    }

    private List<Item> ScanAreaForItems()
    {
        List<Item> foundItems = new List<Item>();
        if (GridManager.Instance == null) return foundItems;

        Item item = GridManager.Instance.GetItemAtGridSpot(occupiedPosition);
        if (item != null && !item.isBeingMoved)
        {
            foundItems.Add(item);
        }

        return foundItems;
    }

    private void TryCollectItemFromWorld()
    {
        if (PlayerInventory.Instance == null) return;

        List<Item> itemsToCollect = ScanAreaForItems();

        Item itemToCollect = itemsToCollect.FirstOrDefault();

        if (itemToCollect == null || itemToCollect.itemData == null)
        {
            return;
        }

        ResourceData newItemResource = itemToCollect.itemData;

        if (trackedResource == null)
        {
            trackedResource = newItemResource;
        }
        else if (trackedResource != newItemResource)
        {
            return;
        }

        int currentCount = PlayerInventory.Instance.GetItemCount(trackedResource);

        if (currentCount < itemLimit)
        {
            PlayerInventory.Instance.AddItem(trackedResource, 1);
            TutorialItemTracker.OnItemMovedByStorageToInventory();
            if (trackedResource != null && trackedResource.resourceName == "Copper Bar")
            {
                TutorialItemTracker.OnCopperBarMovedByStorageToInventory();
            }
            Destroy(itemToCollect.gameObject);

        }
    }

    public void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.OpenStorageLimitUI(this);
        }
    }

    public void SetLimit(int newLimit)
    {
        if (newLimit < 0) newLimit = 0;
        itemLimit = newLimit;

        checkTimer = 0f;

    }

    public ResourceData GetTrackedResource()
    {
        return trackedResource;
    }

    public override string SaveComponentData()
    {
        StorageContainerComponentData data = new StorageContainerComponentData
        {
            hasItemLimit = true,
            itemLimit = this.itemLimit,
            trackedResourceName = this.trackedResource != null ? this.trackedResource.resourceName : null
        };

        return JsonUtility.ToJson(data);
    }

    public override string GetSerializedData()
    {
        return SaveComponentData();
    }

    public override void LoadComponentData(string json)
    {
        if (string.IsNullOrEmpty(json)) return;

        try
        {
            StorageContainerComponentData data = JsonUtility.FromJson<StorageContainerComponentData>(json);

            if (data != null && data.hasItemLimit)
            {
                this.itemLimit = Mathf.Max(0, data.itemLimit);
            }

            if (!string.IsNullOrEmpty(data.trackedResourceName))
            {
                if (PlayerInventory.Instance != null)
                {
                    this.trackedResource = FindResourceByName(data.trackedResourceName);
                }
                else
                {
                    this.trackedResource = Resources.Load<ResourceData>("Items/" + data.trackedResourceName);
                }
            }
        }
        catch (System.Exception e)
        {
        }
    }

    private ResourceData FindResourceByName(string name)
    {
        return PlayerInventory.Instance.GetAllGameResources().FirstOrDefault(r => r.resourceName == name);
    }
}
