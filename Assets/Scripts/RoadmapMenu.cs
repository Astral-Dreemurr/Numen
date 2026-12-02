using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// One stage on the roadmap. Filled in from the Inspector.
/// </summary>
[System.Serializable]
public class StageInfo
{
    public string stageName = "Stage";

    [TextArea(3, 8)]
    public string description;

    [Tooltip("Scene loaded by Enter. Must be added to File > Build Profiles > Scene List.")]
    public string sceneName;

    [Tooltip("The roadmap button for this stage.")]
    public Button button;
}

/// <summary>
/// Roadmap for Numen:
/// - Clicking a stage button shows a details panel (name, description, Enter button)
/// - Enter loads that stage's scene
/// - Back returns to the main menu
/// </summary>
public class RoadmapMenu : MonoBehaviour
{
    [Header("Stages")]
    public StageInfo[] stages;

    [Header("Details Panel")]
    [Tooltip("The panel that appears when a stage is clicked.")]
    public GameObject detailsPanel;
    public TMP_Text stageTitleText;
    public TMP_Text stageDescriptionText;
    public Button enterButton;

    [Tooltip("Optional. A button that hides the details panel.")]
    public Button closeButton;

    [Header("Navigation")]
    public Button backButton;
    public string mainMenuScene = "MainMenuScene";

    StageInfo selectedStage;

    void Start()
    {
        detailsPanel.SetActive(false);

        foreach (StageInfo stage in stages)
        {
            if (stage.button == null) continue;
            StageInfo s = stage; // capture this stage for the click handler
            s.button.onClick.AddListener(() => SelectStage(s));
        }

        enterButton.onClick.AddListener(EnterStage);
        backButton.onClick.AddListener(GoBack);
        if (closeButton != null) closeButton.onClick.AddListener(CloseDetails);
    }

    void SelectStage(StageInfo stage)
    {
        Debug.Log($"[Roadmap] Selected {stage.stageName}.");
        selectedStage = stage;
        stageTitleText.text = stage.stageName;
        stageDescriptionText.text = stage.description;
        detailsPanel.SetActive(true);
    }

    void EnterStage()
    {
        Debug.Log("[Roadmap] Enter clicked.");

        if (selectedStage == null)
        {
            Debug.LogWarning("[Roadmap] Enter clicked, but no stage is selected.");
            return;
        }

        Debug.Log($"[Roadmap] Loading '{selectedStage.sceneName}' for {selectedStage.stageName}.");

        if (!Application.CanStreamedLevelBeLoaded(selectedStage.sceneName))
        {
            Debug.LogWarning($"Scene '{selectedStage.sceneName}' for {selectedStage.stageName} " +
                             "doesn't exist or isn't in File > Build Profiles > Scene List.");
            return;
        }

        SceneTransition.LoadScene(selectedStage.sceneName);
    }

    void CloseDetails()
    {
        selectedStage = null;
        detailsPanel.SetActive(false);
    }

    void GoBack()
    {
        SceneTransition.LoadScene(mainMenuScene);
    }
}
