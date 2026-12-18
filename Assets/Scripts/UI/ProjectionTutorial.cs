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
    private const int MovementStep = 2;
    private const int FourthDimensionRotationStep = 3;
    private const int FinalStep = 4;
    private int tutorialStep;
    public bool IsRotationLesson => tutorialStep == 1 || tutorialStep == FourthDimensionRotationStep;
    public bool IsMovementLesson => tutorialStep == MovementStep;
    public bool IsTutorialActive { get; private set; }
    public int CurrentStep => tutorialStep;

    private static readonly string[] TutorialTitles =
    {
        "Meet the cube", "Try turning it", "Move through a 4D cube",
        "Turn through the fourth dimension", "You're ready to explore"
    };
    private static readonly string[] TutorialDescriptions =
    {
        "This is an ordinary 3D cube. Soon you'll explore slices of shapes with more dimensions. Let's start with one simple action at a time.",
        "In the ROTATION panel on the right, press Play rotation or hold a direction button. Watch the cube turn without changing shape. Right-drag the cube to look around it.",
        "This 4D cube is tilted into the fourth dimension. In TRANSLATION on the right, slowly drag Position along axis 4. Watch the slice shrink and disappear. Reset position brings it back.",
        "In ROTATION on the right, axes 1 and 4 are selected. Press Play rotation or hold a direction to turn this 4D cube through the fourth dimension. Watch the 3D slice change shape.",
        "Keep exploring this 4D slice with the controls on the right. Choose Explore to reveal all the controls. Your shape, view, and rotation will carry over."
    };
    private static readonly string[] MobileTutorialDescriptions =
    {
        TutorialDescriptions[0],
        "Open ROTATE below, then press Play rotation or hold a direction button. Watch the cube turn without changing shape. Drag the cube to look around it.",
        "This 4D cube is tilted into the fourth dimension. Open MOVE below and slowly drag Position along axis 4. Watch the slice shrink and disappear. Reset position brings it back.",
        "Open ROTATE below. Axes 1 and 4 are selected. Press Play rotation or hold a direction to turn the 4D cube. Watch its 3D slice change shape.",
        "Keep exploring this 4D slice. Choose Explore to reveal all the controls. Your shape, view, and rotation will carry over."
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
            // An untilted 4D cube keeps the same slice until it suddenly vanishes.
            // Tilting it makes the slice shrink smoothly as it moves along axis 4.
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
        int previousStep = tutorialStep;
        tutorialStep = Mathf.Clamp(step, 0, TutorialTitles.Length - 1);
        input.AllowKeyboardRotation = IsRotationLesson || tutorialStep == FinalStep;
        input.AllowRandomizeShortcut = false;
        if (tutorialStep < MovementStep) { ResetLessonCube(false); }
        else if (tutorialStep < FinalStep)
        {
            // The 4D lessons share one live cube. Start a new one only when arriving from
            // the 3D lessons, or if the final page was used to choose another dimension.
            bool hasLessonCube = previousStep >= MovementStep && input.dimensionDropdown.value + 3 == 4;
            if (!hasLessonCube) { ResetLessonCube(true); }
        }
        if (tutorialStep == MovementStep)
        {
            // Stop both forms of rotation before hiding that panel so movement is the
            // only change. Returning here keeps any rotation the user made.
            input.SetAutomaticRotation(false);
            input.OnPositiveRotateButtonUp();
            input.OnNegativeRotateButtonUp();
            input.translationAxisDropdown.SetValueWithoutNotify(3);
            input.translationSlider.SetValueWithoutNotify(input.nCubeController.Origin[3]);
        }
        else if (tutorialStep == FourthDimensionRotationStep)
        {
            // The slice may have been moved out of view, so recenter it before turning.
            input.ResetTranslation();
            input.rotationAxisADropdown.value = 0;
            input.rotationAxisBDropdown.value = 3;
        }
        // The final page continues the live cube and view without resetting them.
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
        if (tutorialStep == MovementStep) { UpdateStepLabel(); }
    }

    public void RefreshPresentation()
    {
        foreach (GameObject control in explorerControls) { control.SetActive(!IsTutorialActive); }
        rotationPanel.SetActive(!IsTutorialActive || IsRotationLesson || tutorialStep == FinalStep);
        translationPanel.SetActive(!IsTutorialActive || tutorialStep == MovementStep || tutorialStep == FinalStep);
        rotationFocus.enabled = IsTutorialActive && IsRotationLesson;
        translationFocus.enabled = IsTutorialActive && tutorialStep == MovementStep;
        // Keep the movement lesson on the fourth axis and make the useful portion
        // of the continuous slider easier to explore. Restore the explorer's range.
        bool movementLesson = IsTutorialActive && tutorialStep == MovementStep;
        input.translationAxisDropdown.interactable = !movementLesson;
        input.translationSlider.minValue = movementLesson ? -2.1f : translationMinimum;
        input.translationSlider.maxValue = movementLesson ? 2.1f : translationMaximum;
        randomizeButton.interactable = !IsTutorialActive || tutorialStep == FinalStep;
        tutorialPanel.SetActive(IsTutorialActive);
        startTutorialButton.gameObject.SetActive(!IsTutorialActive);
        previousButton.gameObject.SetActive(tutorialStep > 0);
        previousButton.interactable = tutorialStep > 0;
        if (IsTutorialActive)
        {
            tutorialTitle.text = TutorialTitles[tutorialStep];
            description.text = IsMobileLayout ? MobileTutorialDescriptions[tutorialStep] : TutorialDescriptions[tutorialStep];
            nextLabel.text = tutorialStep == 0 ? "Start" : tutorialStep == TutorialTitles.Length - 1 ? "Explore" : "Next";
        }
        UpdateStepLabel();
    }

    private void UpdateStepLabel()
    {
        if (IsTutorialActive)
        {
            if (IsMobileLayout && tutorialStep > 0 && tutorialStep < FinalStep)
            {
                stepLabel.text = $"{tutorialStep + 1} OF {TutorialTitles.Length}  /  TAP {(tutorialStep == MovementStep ? "MOVE" : "ROTATE")} BELOW";
                return;
            }
            string context = tutorialStep == MovementStep
                ? "AXIS 4: " + input.translationSlider.value.ToString("+0.00;-0.00;0.00", System.Globalization.CultureInfo.InvariantCulture)
                : IsRotationLesson ? "TRY ROTATION ON THE RIGHT" : "TAKE YOUR TIME";
            stepLabel.text = $"{tutorialStep + 1} OF {TutorialTitles.Length}  /  {context}";
        }
    }

    private bool IsMobileLayout => Screen.width < 750 ||
        (Screen.height < 750 && Screen.width < 1000) || Application.isMobilePlatform;

    private void OnDestroy()
    {
        if (previousButton != null) { previousButton.onClick.RemoveListener(Previous); }
        if (nextButton != null) { nextButton.onClick.RemoveListener(Next); }
        if (startTutorialButton != null) { startTutorialButton.onClick.RemoveListener(BeginTutorial); }
        if (tutorialButton != null) { tutorialButton.onClick.RemoveListener(FinishTutorial); }
    }
}
