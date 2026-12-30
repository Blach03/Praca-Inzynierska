using UnityEngine;

public class ResourceDeposit : GridObject
{
    public ResourceData resourceData;

    public override void Awake()
    {
        base.Awake();

        objectType = GridObjectType.ResourceDeposit;
        isBlockingPlacement = false;
    }


    public override void Initialize(Vector2Int gridPos)
    {
        base.Initialize(gridPos);

        if (GridManager.Instance != null)
        {
            transform.position = GridManager.Instance.GridToWorld(gridPos);

            GridManager.Instance.AddGridObject(this, gridPos);
        }
    }

    public Item GetMinedItemPrefab()
    {
        if (resourceData == null)
        {
            return null;
        }

        if (resourceData.itemPrefab == null)
        {
            return null;
        }

        return resourceData.itemPrefab;
    }

    public string GetResourceName() => resourceData != null ? resourceData.resourceName : "Unknown";
}
