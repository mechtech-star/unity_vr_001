using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;

public class StepManager : MonoBehaviour
{
    public UIDocument uiDocument;
    public StepVisualController stepVisualController;
    public MediaPanelController mediaPanelController;

    [Header("Test GLB Prefab")]
    public GameObject modelGLB;

    [Header("Test Images")]
    public Texture2D testImage1;
    public Texture2D testImage2;
    Label titleLabel;
    Label contentText;
    Button backButton;
    Button nextButton;
    Button menuButton;
    Button closeMenuButton;
    VisualElement menuOverlay;
    ScrollView taskTree;

    List<TaskData> tasks;

    int currentTaskIndex = 0;
    int currentStepIndex = 0;

    void Awake()
    {
        var root = uiDocument.rootVisualElement;

        titleLabel = root.Q<Label>("titleLabel");
        contentText = root.Q<Label>("contentText");
        backButton = root.Q<Button>("backButton");
        nextButton = root.Q<Button>("nextButton");
        menuButton = root.Q<Button>("menuButton");
        closeMenuButton = root.Q<Button>("closeMenuButton");
        menuOverlay = root.Q<VisualElement>("menuOverlay");
        taskTree = root.Q<ScrollView>("taskTree");

        backButton.clicked += GoBack;
        nextButton.clicked += GoNext;
        menuButton.clicked += OpenMenu;
        closeMenuButton.clicked += CloseMenu;

        BuildTasks();
    }

    void Start()
    {
        ShowCurrentStep();
    }

    void BuildTasks()
    {
        // Hard-coded test data that references Inspector-assigned prefabs
        tasks = new List<TaskData>
        {
            new TaskData(
                "Task 1: Tool Familiarization",
                new List<StepData>
                {
                    new StepData(
                        "Step 1.1",
                        "Observe the cube in idle state.",
                        modelGLB,
                        "cubeanimation1",
                        testImage1
                    ),
                    new StepData(
                        "Step 1.2",
                        "Rotate the cube.",
                        modelGLB,
                        "cubeanimation2",
                        testImage2
                    )
                }
            ),
            new TaskData(
                "Task 2: Motor Inspection",
                new List<StepData>
                {
                    new StepData(
                        "Step 2.1",
                        "Repeat: observe the cube.",
                        modelGLB,
                        "cubeanimation1",
                        testImage1
                    ),
                    new StepData(
                        "Step 2.2",
                        "Repeat: animate the cube.",
                        modelGLB,
                        "cubeanimation2",
                        null
                    )
                }
            )
        };
    }

    void ShowCurrentStep()
    {
        TaskData task = tasks[currentTaskIndex];
        StepData step = task.steps[currentStepIndex];

        titleLabel.text = $"{task.taskTitle} — {step.title}";
        contentText.text = step.content;

        // 3D
        if (stepVisualController != null)
        {
            stepVisualController.ShowStepVisual(
                step.glbPrefab,
                step.animationClipName
            );
        }

        // Media (Image)
        if (mediaPanelController != null)
        {
            if (step.image != null)
            {
                mediaPanelController.ShowImage(step.image);
            }
            else
            {
                mediaPanelController.Hide();
            }
        }

        backButton.style.display =
            (currentTaskIndex == 0 && currentStepIndex == 0)
                ? DisplayStyle.None
                : DisplayStyle.Flex;

        bool isLastTask = currentTaskIndex == tasks.Count - 1;
        bool isLastStep = currentStepIndex == task.steps.Count - 1;

        nextButton.text =
            (isLastTask && isLastStep) ? "Finish" : "Next";
    }

    void BuildTaskTree()
    {
        taskTree.Clear();

        for (int t = 0; t < tasks.Count; t++)
        {
            int taskIndex = t;

            var taskLabel = new Label(tasks[t].taskTitle);
            taskLabel.AddToClassList("task-header");
            taskTree.Add(taskLabel);

            for (int s = 0; s < tasks[t].steps.Count; s++)
            {
                int stepIndex = s;

                var stepButton = new Button(() =>
                {
                    JumpToStep(taskIndex, stepIndex);
                });

                stepButton.text = $"  • {tasks[t].steps[s].title}";
                stepButton.AddToClassList("step-item");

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

    void GoNext()
    {
        TaskData task = tasks[currentTaskIndex];

        if (currentStepIndex < task.steps.Count - 1)
        {
            currentStepIndex++;
        }
        else if (currentTaskIndex < tasks.Count - 1)
        {
            currentTaskIndex++;
            currentStepIndex = 0;
        }
        else
        {
            Debug.Log("All tasks completed");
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
            currentStepIndex = tasks[currentTaskIndex].steps.Count - 1;
        }

        ShowCurrentStep();
    }
}

/* =======================
   DATA CLASSES (IMPORTANT)
   ======================= */

[System.Serializable]
public class TaskData
{
    public string taskTitle;
    public List<StepData> steps;

    public TaskData(string taskTitle, List<StepData> steps)
    {
        this.taskTitle = taskTitle;
        this.steps = steps;
    }
}

[System.Serializable]
public class StepData
{
    public string title;
    public string content;

    // 3D content
    public GameObject glbPrefab;     // imported GLB prefab
    public string animationClipName; // exact animation name

    // 2D media
    public Texture2D image;          // optional image to display

    public StepData(string title, string content,
                    GameObject glbPrefab,
                    string animationClipName,
                    Texture2D image = null)
    {
        this.title = title;
        this.content = content;
        this.glbPrefab = glbPrefab;
        this.animationClipName = animationClipName;
        this.image = image;
    }
}
