using UnityEngine;
using System.Collections.Generic;

public class MinerBuilding : GridObject
{
    public float baseProductionSpeed = 1.0f;
    public float currentProductionSpeed;
    public float outputInterval => 1.0f / currentProductionSpeed;


    [Header("Miner Output Settings")]
    public float outputSpeed = 3.0f;
    public int outputBufferCapacity = 3;

    private float timer;
    private ResourceDeposit depositToMine;
    private readonly Queue<Item> outputBuffer = new Queue<Item>();

    private static LayerMask itemLayerMask;
    private static Transform itemsContainer;

    public Direction outputDirection = Direction.Right;
    public enum Direction { Right, Down, Left, Up }

    [Header("Extender Settings")]
    public float boostPerExtender = 1.0f;
    private int activeExtendersCount = 0;


    public override void Awake()
    {
        base.Awake();

        objectType = GridObjectType.Building;
        isBlockingPlacement = true;
        size = new Vector2Int(1, 1);

        if (itemLayerMask == 0)
        {
            itemLayerMask = LayerMask.GetMask("Item");
        }
    }

    void Start()
    {
        RecalculateBoost();
        currentProductionSpeed = baseProductionSpeed;
        timer = outputInterval;

        if (GridManager.Instance != null)
        {
            RotateMiner(outputDirection);
        }

        if (itemsContainer == null)
        {
            GameObject containerGO = GameObject.Find("--ITEMS--");
            if (containerGO == null)
            {
                containerGO = new GameObject("--ITEMS--");
                containerGO.transform.position = Vector3.zero;
            }
            itemsContainer = containerGO.transform;
        }

        FindResourceDeposit();
    }

    void Update()
    {
        if (depositToMine == null)
        {
            FindResourceDeposit();
            if (depositToMine == null) return;

            timer = outputInterval;
        }

        TryOutputFromBuffer();

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            MineResourceToBuffer();
            timer = outputInterval;

            TryOutputFromBuffer();
        }
    }

    private void FindResourceDeposit()
    {
        if (GridManager.Instance == null) return;

        List<GridObject> objectsOnTile = GridManager.Instance.GetGridObjects(GetGridPosition());
        if (objectsOnTile == null)
        {
            depositToMine = null;
            return;
        }

        depositToMine = null;
        for (int i = 0; i < objectsOnTile.Count; i++)
        {
            GridObject obj = objectsOnTile[i];
            if (obj == null) continue;

            ResourceDeposit deposit = obj as ResourceDeposit;
            if (deposit != null)
            {
                depositToMine = deposit;
                break;
            }
        }

        if (depositToMine != null)
        {
        }
    }

    private void MineResourceToBuffer()
    {
        if (depositToMine == null) return;
        if (outputBuffer.Count >= outputBufferCapacity) return;

        Item itemPrefabToSpawn = depositToMine.GetMinedItemPrefab();
        if (itemPrefabToSpawn == null) return;

        outputBuffer.Enqueue(itemPrefabToSpawn);
    }

    private void TryOutputFromBuffer()
    {
        if (outputBuffer.Count == 0) return;
        if (GridManager.Instance == null) return;

        Vector2Int minerGridPosition = GetGridPosition();
        Vector2Int outputGridPosition = GetOutputGridPosition();

        Vector3 outputWorldPosition = GridManager.Instance.GridToWorld(outputGridPosition);

        if (IsOutputBlocked(outputWorldPosition))
        {
            return;
        }

        Vector3 minerWorldPosition = GridManager.Instance.GridToWorld(minerGridPosition);
        Vector3 outputVector = outputWorldPosition - minerWorldPosition;
        Vector3 startWorldPosition = minerWorldPosition + (outputVector / 2.0f);

        Item itemPrefabToSpawn = outputBuffer.Peek();
        if (itemPrefabToSpawn == null)
        {
            outputBuffer.Dequeue();
            return;
        }

        Item newItem = Instantiate(itemPrefabToSpawn, startWorldPosition, Quaternion.identity, itemsContainer);


        if (newItem != null)
        {


            newItem.SetTargetPosition(outputWorldPosition, outputSpeed);
            outputBuffer.Dequeue();
        }
        else
        {
        }
    }

    private bool IsOutputBlocked(Vector3 outputWorldPosition)
    {
        Vector2Int outputGridPosition = GridManager.Instance.WorldToGrid(outputWorldPosition);
        return GridManager.Instance.IsGridSpotReserved(outputGridPosition) ||
               GridManager.Instance.IsGridSpotOccupied(outputGridPosition);
    }

    public void RotateMiner(Direction newDirection)
    {
        outputDirection = newDirection;
        float angle = 0;
        switch (outputDirection)
        {
            case Direction.Up: angle = 180; break;
            case Direction.Down: angle = 0; break;
            case Direction.Left: angle = -90; break;
            case Direction.Right: angle = 90; break;
        }
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    private Vector2Int GetOutputGridPosition()
    {
        Vector2Int currentGridPos = GetGridPosition();
        switch (outputDirection)
        {
            case Direction.Up: return new Vector2Int(currentGridPos.x, currentGridPos.y + 1);
            case Direction.Down: return new Vector2Int(currentGridPos.x, currentGridPos.y - 1);
            case Direction.Left: return new Vector2Int(currentGridPos.x - 1, currentGridPos.y);
            case Direction.Right: return new Vector2Int(currentGridPos.x + 1, currentGridPos.y);
            default: return currentGridPos;
        }
    }

    [System.Serializable]
    public class BuildingSaveData
    {
        public int outputDirectionInt;
        public string activeRecipeName;
    }

    public override string GetSerializedData()
    {
        BuildingSaveData data = new BuildingSaveData();

        data.outputDirectionInt = (int)this.outputDirection;

        return JsonUtility.ToJson(data);
    }

    public override void LoadComponentData(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        BuildingSaveData data = JsonUtility.FromJson<BuildingSaveData>(json);

        this.outputDirection = (Direction)data.outputDirectionInt;

        RotateMiner(this.outputDirection);

    }

    public void RecalculateBoost()
    {
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        Vector2Int myPos = GetGridPosition();
        visited.Add(myPos);

        int totalExtenders = CountAllConnectedExtenders(myPos, visited);

        totalExtenders = Mathf.Min(totalExtenders, 100);

        float multiplier = 1f + totalExtenders;
        currentProductionSpeed = baseProductionSpeed * multiplier;
        timer = Mathf.Min(timer, outputInterval);

    }

    private int CountAllConnectedExtenders(Vector2Int currentPoint, HashSet<Vector2Int> visited)
    {
        if (visited.Count > 100) return 0;

        int count = 0;
        Vector2Int[] neighbors = {
        currentPoint + Vector2Int.up,
        currentPoint + Vector2Int.down,
        currentPoint + Vector2Int.left,
        currentPoint + Vector2Int.right
    };

        foreach (Vector2Int nPos in neighbors)
        {
            if (visited.Contains(nPos)) continue;

            var objects = GridManager.Instance.GetGridObjects(nPos);
            if (objects == null) continue;

            MinerExtender extender = null;
            for (int i = 0; i < objects.Count; i++)
            {
                GridObject obj = objects[i];
                if (obj == null) continue;

                extender = obj as MinerExtender;
                if (extender != null)
                {
                    break;
                }
            }

            if (extender != null && extender.GetTargetGridPosition() == currentPoint)
            {
                if (IsSameDepositType(nPos))
                {
                    visited.Add(nPos);
                    count += 1 + CountAllConnectedExtenders(nPos, visited);
                }
                else
                {
                }
            }
        }
        return count;
    }

    private bool IsSameDepositType(Vector2Int pos)
    {
        ResourceDeposit myDeposit = GetFirstDepositAt(GetGridPosition());
        ResourceDeposit targetDeposit = GetFirstDepositAt(pos);

        if (myDeposit == null || targetDeposit == null) return false;

        return myDeposit.resourceData.resourceName == targetDeposit.resourceData.resourceName;
    }

    private ResourceDeposit GetFirstDepositAt(Vector2Int gridPos)
    {
        if (GridManager.Instance == null) return null;

        List<GridObject> objects = GridManager.Instance.GetGridObjects(gridPos);
        if (objects == null) return null;

        for (int i = 0; i < objects.Count; i++)
        {
            GridObject obj = objects[i];
            if (obj == null) continue;

            ResourceDeposit deposit = obj as ResourceDeposit;
            if (deposit != null)
            {
                return deposit;
            }
        }

        return null;
    }
}
