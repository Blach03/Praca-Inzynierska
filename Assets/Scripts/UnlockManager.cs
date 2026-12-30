using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class UnlockManager : MonoBehaviour
{
    [Header("UI Buttons")]
    [SerializeField] private GameObject assemblerButton;
    [SerializeField] private GameObject overheadConveyorButton;
    [SerializeField] private GameObject minerExtenderButton;
    [SerializeField] private GameObject rocketSiloButton;

    void Start()
    {
        StartCoroutine(InitialRefreshRoutine());
    }

    private IEnumerator InitialRefreshRoutine()
    {
        float timer = 0;
        while (TechTreeManager.Instance == null && timer < 5f)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        RefreshUnlocks();
    }

    public void RefreshUnlocks()
    {
        TechTreeManager tree = TechTreeManager.Instance;

        if (tree == null)
        {
            tree = Object.FindObjectsByType<TechTreeManager>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        }

        if (tree == null) return;
        if (assemblerButton != null)
        {
            assemblerButton.SetActive(tree.IsResearched("t1"));
        }
        if (overheadConveyorButton != null)
        {
            overheadConveyorButton.SetActive(tree.IsResearched("t2"));
        }
        if (minerExtenderButton != null)
        {
            minerExtenderButton.SetActive(tree.IsResearched("t11"));
        }
        if (rocketSiloButton != null)
        {
            rocketSiloButton.SetActive(tree.IsResearched("t25"));
        }

    }
}
