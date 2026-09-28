using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A first-visit introduction that uses the explorer controls.</summary>
[DefaultExecutionOrder(100)]
public class ProjectionTutorial : MonoBehaviour
{
    [SerializeField] private InputManager input;
    [SerializeField] private TMP_Text description;
    [SerializeField] private TMP_Text stepLabel;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text heading;
    [SerializeField] private TMP_Text tutorialTitle;
    [SerializeField] private Button tutorialButton;
    [SerializeField] private Button startTutorialButton;
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private TMP_Text nextLabel;
    [SerializeField] private GameObject[] explorerControls;
    [SerializeField] private GameObject rotationPanel;
    [SerializeField] private GameObject translationPanel;
    [SerializeField] private Outline rotationFocus;
    [SerializeField] private Outline translationFocus;
    [SerializeField] private Button randomizeButton;

    private float translationMinimum;
    private float translationMaximum;

    private const string IntroPreference = "NCube.IntroCompleted.v1";
    private int tutorialStep;
    public bool IsTutorialActive { get; private set; }

    private static readonly string[] TutorialTitles =
    {
        "Meet the cube", "Try turning it", "Move through a 4D cube",
        "Turn through the fourth dimension", "You're ready to explore"
    };
    private static readonly string[] TutorialDescriptions =
    {
        "This is an ordinary 3D cube. Soon you'll explore slices of shapes with more dimensions. Let's start with one simple action at a time.",
        "In the ROTATION panel on the right, press Play rotation or hold a direction button. Watch the cube turn without changing shape. Right-drag the cube to look around it.",
        "This 4D cube starts tilted into the fourth direction. In TRANSLATION on the right, slowly drag Position left or right. Watch the slice taper away. Reset position brings it back.",
        "In ROTATION on the right, axes 1 and 4 are selected. Press Play rotation or hold a direction. The 3D slice changes shape as different parts pass through it.",
        "Keep exploring this 4D slice with the controls on the right. Choose Explore to reveal all the controls. Your shape, view, and rotation will carry over."
    };

    private Transform viewCamera;
    private Transform viewRig;
    private Vector3 cameraPosition;
    private Quaternion cameraRotation;
    private Vector3 rigPosition;
    private Quaternion rigRotation;

    private void Awake()
    {
        viewCamera = input.mainCamera.transform;
        translationMinimum = input.translationSlider.minValue;
        translationMaximum = input.translationSlider.maxValue;
        cameraPosition = viewCamera.localPosition;
        cameraRotation = viewCamera.localRotation;
        viewRig = viewCamera.parent;
        if (viewRig != null)
        {
            rigPosition = viewRig.localPosition;
            rigRotation = viewRig.localRotation;
        }
    }

    private void Start()
    {
        previousButton.onClick.AddListener(Previous);
        nextButton.onClick.AddListener(Next);
        tutorialButton.onClick.AddListener(FinishTutorial);
        startTutorialButton.onClick.AddListener(BeginTutorial);
        if (PlayerPrefs.GetInt(IntroPreference, 0) == 0) { BeginTutorial(); }
        else { RefreshPresentation(); }
    }

    private void ResetLessonCube(bool fourthDimension)
    {
        input.ResetForTutorial(fourthDimension ? 4 : 3, 1, fourthDimension ? 4 : 2,
            fourthDimension ? 4 : 3);
        if (fourthDimension)
        {
            input.nCubeController.Rotate(1, 4, 30 * Mathf.Deg2Rad);
            input.nCubeController.Rotate(2, 4, 25 * Mathf.Deg2Rad);
            input.nCubeController.Rotate(3, 4, 20 * Mathf.Deg2Rad);
        }
        input.nCubeController.FindIntersection();
        viewCamera.SetLocalPositionAndRotation(cameraPosition, cameraRotation);
        if (viewRig != null) { viewRig.SetLocalPositionAndRotation(rigPosition, rigRotation); }
    }

    public void BeginTutorial()
    {
        IsTutorialActive = true;
        SetTutorialStep(0);
    }

    public void FinishTutorial()
    {
        IsTutorialActive = false;
        input.AllowKeyboardRotation = true;
        input.AllowRandomizeShortcut = true;
        PlayerPrefs.SetInt(IntroPreference, 1);
        PlayerPrefs.Save();
        RefreshPresentation();
    }

    private void SetTutorialStep(int step)
    {
        tutorialStep = Mathf.Clamp(step, 0, TutorialTitles.Length - 1);
        input.AllowKeyboardRotation = tutorialStep == 1 || tutorialStep >= 3;
        input.AllowRandomizeShortcut = false;
        // The final page is a continuation of the live scene, including its camera,
        // chosen axes, translation and playback. It must not reset the lesson.
        if (tutorialStep < 4) { ResetLessonCube(tutorialStep >= 2); }
        RefreshPresentation();
    }

    private void Previous()
    {
        if (IsTutorialActive) { SetTutorialStep(tutorialStep - 1); }
    }

    private void Next()
    {
        if (!IsTutorialActive) { return; }
        if (tutorialStep == TutorialTitles.Length - 1) { FinishTutorial(); }
        else { SetTutorialStep(tutorialStep + 1); }
    }

    private void Update()
    {
        if (!IsTutorialActive) { return; }
        // Match the focus border to the current theme, including theme changes.
        if (rotationFocus.effectColor != heading.color) { rotationFocus.effectColor = heading.color; }
        if (translationFocus.effectColor != heading.color) { translationFocus.effectColor = heading.color; }
        if (tutorialStep == 2) { UpdateStepLabel(); }
    }

    private void RefreshPresentation()
    {
        foreach (GameObject control in explorerControls) { control.SetActive(!IsTutorialActive); }
        rotationPanel.SetActive(!IsTutorialActive || tutorialStep == 1 || tutorialStep >= 3);
        translationPanel.SetActive(!IsTutorialActive || tutorialStep == 2 || tutorialStep == 4);
        rotationFocus.enabled = IsTutorialActive && (tutorialStep == 1 || tutorialStep == 3);
        translationFocus.enabled = IsTutorialActive && tutorialStep == 2;
        // Keep the movement lesson on the fourth axis and make the useful portion
        // of the continuous slider easier to explore. Restore the explorer's range.
        bool movementLesson = IsTutorialActive && tutorialStep == 2;
        input.translationAxisDropdown.interactable = !movementLesson;
        input.translationSlider.minValue = movementLesson ? -2.1f : translationMinimum;
        input.translationSlider.maxValue = movementLesson ? 2.1f : translationMaximum;
        randomizeButton.interactable = !IsTutorialActive || tutorialStep == 4;
        tutorialPanel.SetActive(IsTutorialActive);
        startTutorialButton.gameObject.SetActive(!IsTutorialActive);
        previousButton.gameObject.SetActive(tutorialStep > 0);
        previousButton.interactable = tutorialStep > 0;
        if (IsTutorialActive)
        {
            tutorialTitle.text = TutorialTitles[tutorialStep];
            description.text = TutorialDescriptions[tutorialStep];
            nextLabel.text = tutorialStep == 0 ? "Start" : tutorialStep == TutorialTitles.Length - 1 ? "Explore" : "Next";
        }
        UpdateStepLabel();
    }

    private void UpdateStepLabel()
    {
        if (IsTutorialActive)
        {
            string context = tutorialStep == 2
                ? "AXIS 4: " + input.translationSlider.value.ToString("+0.00;-0.00;0.00", System.Globalization.CultureInfo.InvariantCulture)
                : tutorialStep == 1 || tutorialStep == 3 ? "TRY ROTATION ON THE RIGHT" : "TAKE YOUR TIME";
            stepLabel.text = $"{tutorialStep + 1} OF {TutorialTitles.Length}  /  {context}";
        }
    }

    private void OnDestroy()
    {
        if (previousButton != null) { previousButton.onClick.RemoveListener(Previous); }
        if (nextButton != null) { nextButton.onClick.RemoveListener(Next); }
        if (startTutorialButton != null) { startTutorialButton.onClick.RemoveListener(BeginTutorial); }
        if (tutorialButton != null) { tutorialButton.onClick.RemoveListener(FinishTutorial); }
    }
}
