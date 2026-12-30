using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class PumpjackBuilding : GridObject
{
    [Header("Ustawienia Wydobycia")]
    public ResourceData oilResourceData;
    public float productionPerSecond = 0.2f;

    private bool isOnFluidDeposit = false;

    public ResourceData currentExtractedResource;

    public override void Awake()
    {
        base.Awake();
        objectType = GridObjectType.Building;
        isBlockingPlacement = true;
        size = new Vector2Int(1, 1);
    }

    void Start()
    {
        isOnFluidDeposit = CheckIfOnFluidDeposit();

        if (!isOnFluidDeposit)
        {
        }
        else
        {
            NotifyAdjacentPipes();
        }
    }


    private bool CheckIfOnFluidDeposit()
    {
        if (GridManager.Instance == null) return false;

        var deposit = GridManager.Instance.GetGridObjects(occupiedPosition)
                            .OfType<ResourceDeposit>().FirstOrDefault();

        if (deposit != null && (deposit.resourceData.resourceName == "Oil" || deposit.resourceData.resourceName == "Water"))
        {
            currentExtractedResource = deposit.resourceData;
            return true;
        }

        currentExtractedResource = null;
        return false;
    }

    public float GetCurrentOutput()
    {
        return isOnFluidDeposit ? productionPerSecond : 0f;
    }

    public void NotifyAdjacentPipes()
    {
        Vector2Int[] neighbors = {
            occupiedPosition + Vector2Int.up,
            occupiedPosition + Vector2Int.down,
            occupiedPosition + Vector2Int.left,
            occupiedPosition + Vector2Int.right
        };

        foreach (Vector2Int nPos in neighbors)
        {
            var pipe = GridManager.Instance.GetGridObjects(nPos)?.OfType<PipeBuilding>().FirstOrDefault();
            if (pipe != null)
            {
                pipe.UpdatePipeVisuals();
                pipe.RefreshNetwork();
            }
        }
    }

    private void OnDestroy()
    {
        NotifyAdjacentPipes();
    }
}
