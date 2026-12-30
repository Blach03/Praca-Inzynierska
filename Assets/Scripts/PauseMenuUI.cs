using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PauseMenuUI : MonoBehaviour
{
    [Header("UI Components")]
    public GameObject mainPanel;
    public GameObject saveWindow;
    public GameObject overwriteConfirmPanel;
    public GameObject settingsPanel;
    public AudioSettingsUI audioSettingsUI;

    [Header("Save List Settings")]
    public Transform saveListContainer;
    public GameObject saveSlotPrefab;
    public TMP_InputField newSaveInputField;

    private string selectedFileName;

    public void OnCancelClicked()
    {
        saveWindow.SetActive(false);
    }

    public void OnResumeClicked()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (mainPanel != null) mainPanel.SetActive(true);

        UIManager.Instance.ClosePauseMenu();
    }

    public void OnOpenSaveWindowClicked()
    {
        saveWindow.SetActive(true);
        RefreshSaveList();
    }

    public void RefreshSaveList()
    {
        foreach (Transform child in saveListContainer) Destroy(child.gameObject);

        FileInfo[] saves = SaveManager.Instance.GetAllSaveFiles();
        foreach (FileInfo save in saves)
        {
            GameObject slot = Instantiate(saveSlotPrefab, saveListContainer);
            string cleanName = save.Name.Replace(".json", "");
            slot.GetComponentInChildren<TextMeshProUGUI>().text = $"{cleanName}\n<size=50%>{save.LastWriteTime}</size>";

            slot.GetComponent<Button>().onClick.AddListener(() => {
                PrepareOverwrite(save.Name);
            });
        }

        RebuildSaveListLayout();
    }

    private void RebuildSaveListLayout()
    {
        if (saveListContainer == null)
        {
            return;
        }

        RectTransform contentRect = saveListContainer as RectTransform ?? saveListContainer.GetComponent<RectTransform>();
        if (contentRect == null)
        {
            return;
        }

        VerticalLayoutGroup layoutGroup = contentRect.GetComponent<VerticalLayoutGroup>();
        if (layoutGroup != null)
        {
            layoutGroup.childControlHeight = true;
            layoutGroup.childForceExpandHeight = false;
        }

        ContentSizeFitter fitter = contentRect.GetComponent<ContentSizeFitter>();
        if (fitter == null)
        {
            fitter = contentRect.gameObject.AddComponent<ContentSizeFitter>();
        }

        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);

        ScrollRect scrollRect = contentRect.GetComponentInParent<ScrollRect>(true);
        if (scrollRect != null)
        {
            scrollRect.content = contentRect;
            scrollRect.StopMovement();
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private void PrepareOverwrite(string fileName)
    {
        selectedFileName = fileName;
        overwriteConfirmPanel.SetActive(true);
    }

    public void ConfirmOverwrite()
    {
        SaveManager.Instance.SaveGameWithName(selectedFileName);
        overwriteConfirmPanel.SetActive(false);
        RefreshSaveList();
        saveWindow.SetActive(false);
    }

    public void DeclineOverwrite()
    {
        overwriteConfirmPanel.SetActive(false);
    }

    public void OnSaveClicked()
    {
        string newName = newSaveInputField.text;
        if (string.IsNullOrWhiteSpace(newName)) return;

        SaveManager.Instance.SaveGameWithName(newName);
        newSaveInputField.text = "";
        RefreshSaveList();
        saveWindow.SetActive(false);
    }

    public void OnSettingsClicked()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
        }

        if (ShouldHideMainPanelWhenOpeningSettings())
        {
            mainPanel.SetActive(false);
        }

        audioSettingsUI?.RefreshFromAudioManager();
    }

    public void OnSettingsBackClicked()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        if (mainPanel != null)
        {
            mainPanel.SetActive(true);
        }
    }

    public bool HandleEscapeInPauseMenu()
    {
        if (overwriteConfirmPanel != null && overwriteConfirmPanel.activeSelf)
        {
            DeclineOverwrite();
            return true;
        }

        if (saveWindow != null && saveWindow.activeSelf)
        {
            OnCancelClicked();
            return true;
        }

        if (settingsPanel != null && settingsPanel.activeSelf)
        {
            OnSettingsBackClicked();
            return true;
        }

        return false;
    }

    private bool ShouldHideMainPanelWhenOpeningSettings()
    {
        if (mainPanel == null)
        {
            return false;
        }

        if (settingsPanel == null)
        {
            return true;
        }

        if (mainPanel == settingsPanel)
        {
            return false;
        }

        if (settingsPanel.transform.IsChildOf(mainPanel.transform))
        {
            return false;
        }

        return true;
    }

    public void OnSaveandExitClicked()
    {
        SaveManager.Instance.SaveGame();


        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
