using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class CameraController : MonoBehaviour
{
    public float baseMoveSpeed = 15f;

    public float zoomSpeed = 5f;
    public float minZoom = 5f;
    public float maxZoom = 50f;

    [Header("Infinite Generation")]
    public WorldGenerator worldGenerator;
    public int viewDistanceChunks = 2;
    private Vector2Int lastChunkCoords = new Vector2Int(-999, -999);

    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null)
        {
            enabled = false;
        }
        if (minZoom <= 0f)
        {
            minZoom = 1f;
        }
    }

    void Update()
    {
        if (!IsCameraMovementBlocked())
        {
            HandleMovement();
        }

        if (!IsCameraZoomBlocked())
        {
            HandleZoom();
        }

        HandleGridClickInteraction();

        CheckForNewChunks();

        if (Input.GetKeyDown(KeyCode.H))
        {
            GoToHome();
        }
    }

    public void GoToHome()
    {
        transform.position = new Vector3(0, 0, transform.position.z);

        if (cam != null) cam.orthographicSize = 15f;

    }

    void CheckForNewChunks()
    {
        if (worldGenerator == null) return;

        int chunkSize = worldGenerator.chunkSize;
        int currentChunkX = Mathf.RoundToInt(transform.position.x / chunkSize);
        int currentChunkY = Mathf.RoundToInt(transform.position.y / chunkSize);

        Vector2Int currentCoords = new Vector2Int(currentChunkX, currentChunkY);

        if (currentCoords != lastChunkCoords)
        {
            lastChunkCoords = currentCoords;

            for (int x = -viewDistanceChunks; x <= viewDistanceChunks; x++)
            {
                for (int y = -viewDistanceChunks; y <= viewDistanceChunks; y++)
                {
                    ChunkCoords targetCoords = new ChunkCoords(currentChunkX + x, currentChunkY + y);
                    worldGenerator.TryGenerateChunk(targetCoords);
                }
            }
        }
    }

    public void ForceRefreshChunks()
    {
        lastChunkCoords = new Vector2Int(-999, -999);
        CheckForNewChunks();
    }

    void HandleMovement()
    {
        float currentZoomLevel = cam.orthographicSize;

        float speedMultiplier = currentZoomLevel / minZoom;
        float currentMoveSpeed = baseMoveSpeed * speedMultiplier;

        float horizontalInput = Input.GetAxis("Horizontal");
        float verticalInput = Input.GetAxis("Vertical");

        Vector3 movement = new Vector3(horizontalInput, verticalInput, 0) * currentMoveSpeed * Time.deltaTime;
        transform.position += movement;

        Vector3 currentPosition = transform.position;

        transform.position = currentPosition;
    }

    void HandleZoom()
    {
        float scrollInput = Input.GetAxis("Mouse ScrollWheel");

        if (scrollInput != 0f)
        {
            float newSize = cam.orthographicSize - scrollInput * zoomSpeed;
            cam.orthographicSize = Mathf.Clamp(newSize, minZoom, maxZoom);
        }
    }

    private static bool IsCameraMovementBlocked()
    {
        return Time.timeScale == 0f;
    }

    private static bool IsCameraZoomBlocked()
    {
        return Time.timeScale == 0f || IsPointerOverUi();
    }

    private static bool IsPointerOverUi()
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        return EventSystem.current.IsPointerOverGameObject();
    }

    private void HandleGridClickInteraction()
    {
        if (!Input.GetMouseButtonDown(0) || Time.timeScale == 0f)
        {
            return;
        }

        if (IsPointerOverUi() || GridManager.Instance == null || cam == null)
        {
            return;
        }

        if (PlacementManager.Instance != null && PlacementManager.Instance.IsPlacementOrAreaToolActive())
        {
            return;
        }

        Vector3 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
        mouseWorld.z = 0f;
        Vector2Int gridPos = GridManager.Instance.WorldToGrid(mouseWorld);

        List<GridObject> objects = GridManager.Instance.GetGridObjects(gridPos);
        if (objects == null || objects.Count == 0)
        {
            return;
        }

        GridObject clickedObject = SelectTopInteractiveObject(objects);
        if (clickedObject == null)
        {
            return;
        }

        clickedObject.gameObject.SendMessage("OnMouseDown", SendMessageOptions.DontRequireReceiver);
    }

    private static GridObject SelectTopInteractiveObject(List<GridObject> objects)
    {
        GridObject best = null;
        int bestScore = int.MinValue;

        for (int i = 0; i < objects.Count; i++)
        {
            GridObject current = objects[i];
            if (current == null || current.objectType == GridObjectType.ResourceDeposit)
            {
                continue;
            }

            int score = 0;
            if (current is PipeBuilding)
            {
                score = 100;
            }
            else if (current.objectType == GridObjectType.Building)
            {
                score = 90;
            }
            else if (current.isBlockingPlacement)
            {
                score = 50;
            }
            else if (current.objectType == GridObjectType.OverheadConveyor || current.objectType == GridObjectType.ConveyorBelt)
            {
                score = 20;
            }

            if (score > bestScore)
            {
                bestScore = score;
                best = current;
            }
        }

        return best;
    }
}
