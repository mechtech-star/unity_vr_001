using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;

/// <summary>
/// Drives the training flow.
/// All step / task data now comes from the training JSON via TrainingDataLoader.
/// Assets (prefabs, textures) are resolved at load-time through Resources.Load.
/// During production the loader can be swapped to fetch from a server.
/// </summary>
public class StepManager : MonoBehaviour
{
    [Header("UI")]
    public UIDocument uiDocument;

    [Header("Controllers")]
    public StepVisualController stepVisualController;
    public MediaPanelController mediaPanelController;

    [Header("Data")]
    public TrainingDataLoader dataLoader;

    // ── UI references ────────────────────────────────────────────────
    Label titleLabel;
    Label contentText;
    Label moduleTitle;
    Label stepCounter;
    Button backButton;
    Button nextButton;
    Button menuButton;
    Button closeMenuButton;
    VisualElement menuOverlay;
    ScrollView taskTree;

    // ── Runtime state ────────────────────────────────────────────────
    TrainingModuleData moduleData;
    int currentTaskIndex = 0;
    int currentStepIndex = 0;

    // Flat list for global step numbering ("Step 3 / 10")
    List<(int taskIdx, int stepIdx)> flatStepMap = new List<(int, int)>();

    // ─────────────────────────────────────────────────────────────────
    void Awake()
    {
        var root = uiDocument.rootVisualElement;

        titleLabel      = root.Q<Label>("titleLabel");
        contentText     = root.Q<Label>("contentText");
        backButton      = root.Q<Button>("backButton");
        nextButton      = root.Q<Button>("nextButton");
        menuButton      = root.Q<Button>("menuButton");
        closeMenuButton = root.Q<Button>("closeMenuButton");
        menuOverlay     = root.Q<VisualElement>("menuOverlay");
        taskTree        = root.Q<ScrollView>("taskTree");

        backButton.clicked      += GoBack;
        nextButton.clicked      += GoNext;
        menuButton.clicked      += OpenMenu;
        closeMenuButton.clicked += CloseMenu;
    }

    void Start()
    {
        LoadTrainingData();
        ShowCurrentStep();
    }

    // ── Data loading ─────────────────────────────────────────────────
    void LoadTrainingData()
    {
        if (dataLoader == null)
        {
            Debug.LogError("[StepManager] No TrainingDataLoader assigned!");
            return;
        }

        moduleData = dataLoader.Load();

        if (moduleData == null) return;

        // Build a flat index so we can display "Step N / Total"
        flatStepMap.Clear();
        for (int t = 0; t < moduleData.tasks.Count; t++)
            for (int s = 0; s < moduleData.tasks[t].steps.Count; s++)
                flatStepMap.Add((t, s));

        Debug.Log($"[StepManager] Module '{moduleData.title}' ready — " +
                  $"{moduleData.tasks.Count} task(s), {flatStepMap.Count} total step(s).");
    }

    // ── Display ──────────────────────────────────────────────────────
    void ShowCurrentStep()
    {
        if (moduleData == null) return;

        TrainingTaskData task = moduleData.tasks[currentTaskIndex];
        TrainingStepData step = task.steps[currentStepIndex];

        // Title bar
        titleLabel.text = $"{task.taskTitle} — {step.title}";

        // Description body
        contentText.text = step.description;

        // ── 3D model ─────────────────────────────────────────────────
        if (stepVisualController != null)
        {
            if (step.model != null && !string.IsNullOrEmpty(step.model.path))
            {
                GameObject prefab = dataLoader.ResolvePrefab(step.model.path);
                SpawnData spawn   = step.model.spawn;

                stepVisualController.ShowStepVisual(
                    prefab,
                    step.model.animation,
                    spawn != null ? spawn.Position : Vector3.zero,
                    spawn != null ? spawn.Rotation : Quaternion.identity,
                    spawn != null ? spawn.Scale    : 1f,
                    step.model.path
                );
            }
            else
            {
                stepVisualController.Clear();
            }
        }

        // ── 2D media (image) ────────────────────────────────────────
        if (mediaPanelController != null)
        {
            if (step.media != null && step.media.type == "image")
            {
                Texture2D tex = dataLoader.ResolveTexture(step.media.path);
                if (tex != null)
                    mediaPanelController.ShowImage(tex);
                else
                    mediaPanelController.Hide();
            }
            else
            {
                mediaPanelController.Hide();
            }
        }

        // ── Nav button visibility ───────────────────────────────────
        backButton.style.display =
            (currentTaskIndex == 0 && currentStepIndex == 0)
                ? DisplayStyle.None
                : DisplayStyle.Flex;

        bool isLast = (currentTaskIndex == moduleData.tasks.Count - 1)
                   && (currentStepIndex == task.steps.Count - 1);

        nextButton.text = isLast ? "Finish" : "Next";

        // Log step metadata for debugging
        LogStepInfo(step);
    }

    void LogStepInfo(TrainingStepData step)
    {
        string info = $"[Step {step.stepId}] type={step.instructionType}";

        if (step.completionCriteria != null)
            info += $"  completion={step.completionCriteria.type}:{step.completionCriteria.value}";

        if (step.interactions != null)
            info += $"  action={step.interactions.requiredAction}" +
                    $"  target={step.interactions.target}";

        Debug.Log(info);
    }

    // ── Task-tree side-menu ──────────────────────────────────────────
    void BuildTaskTree()
    {
        taskTree.Clear();

        for (int t = 0; t < moduleData.tasks.Count; t++)
        {
            int taskIndex = t;
            var taskData  = moduleData.tasks[t];

            var taskLabel = new Label(taskData.taskTitle);
            taskLabel.AddToClassList("task-header");

            if (t == currentTaskIndex)
                taskLabel.AddToClassList("task-header--active");

            taskTree.Add(taskLabel);

            for (int s = 0; s < taskData.steps.Count; s++)
            {
                int stepIndex = s;

                var stepButton = new Button(() => JumpToStep(taskIndex, stepIndex));
                stepButton.text = $"  • {taskData.steps[s].title}";
                stepButton.AddToClassList("step-item");

                if (t == currentTaskIndex && s == currentStepIndex)
                    stepButton.AddToClassList("step-item--active");

                taskTree.Add(stepButton);
            }
        }
    }

    void JumpToStep(int taskIndex, int stepIndex)
    {
        currentTaskIndex = taskIndex;
        currentStepIndex = stepIndex;
        CloseMenu();
        ShowCurrentStep();
    }

    void OpenMenu()
    {
        BuildTaskTree();
        menuOverlay.RemoveFromClassList("hidden");
    }

    void CloseMenu()
    {
        menuOverlay.AddToClassList("hidden");
    }

    // ── Navigation ───────────────────────────────────────────────────
    void GoNext()
    {
        var task = moduleData.tasks[currentTaskIndex];

        if (currentStepIndex < task.steps.Count - 1)
        {
            currentStepIndex++;
        }
        else if (currentTaskIndex < moduleData.tasks.Count - 1)
        {
            currentTaskIndex++;
            currentStepIndex = 0;
        }
        else
        {
            Debug.Log("[StepManager] All tasks completed!");
            return;
        }

        ShowCurrentStep();
    }

    void GoBack()
    {
        if (currentStepIndex > 0)
        {
            currentStepIndex--;
        }
        else if (currentTaskIndex > 0)
        {
            currentTaskIndex--;
            currentStepIndex = moduleData.tasks[currentTaskIndex].steps.Count - 1;
        }

        ShowCurrentStep();
    }

    // ── Public accessors (for other systems) ─────────────────────────
    public TrainingStepData GetCurrentStepData()
    {
        if (moduleData == null) return null;
        return moduleData.tasks[currentTaskIndex].steps[currentStepIndex];
    }

    public TrainingModuleData GetModuleData() => moduleData;
}
