using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InputManager : MonoBehaviour
{
    public NCubeController nCubeController;
    public GameObject mainCamera;
    public int initialDimension = 4;

    // Cube settings
    public TMP_Dropdown dimensionDropdown;

    // Translation
    public TMP_Dropdown translationAxisDropdown;
    public Slider translationSlider;

    // Rotation
    public GameObject rotationParent;
    public TMP_Dropdown rotationAxisADropdown;
    public TMP_Dropdown rotationAxisBDropdown;

    [Header("Automatic rotation")]
    public Button autoRotationButton;
    public TMP_Text autoRotationButtonLabel;
    public Slider autoRotationSpeedSlider;
    public TMP_Text autoRotationSpeedLabel;
    [SerializeField, Range(5, 60)] private float autoRotationSpeedDegrees = 18;

    public bool IsAutoRotating { get; private set; }
    public bool AllowKeyboardRotation { get; set; } = true;
    public bool AllowRandomizeShortcut { get; set; } = true;

    private bool positiveRotateHeldDown;
    private bool negativeRotateHeldDown;

    public float keySensitivity = 1.5f;
    public float scrollSensitivity = 20f;

    private const int MAX_DIMENSION = 10;

    // Start is called before the first frame update
    void Start()
    {
        initialDimension = Mathf.Clamp(initialDimension, 3, MAX_DIMENSION);
        PopulateDimensionDropdown();
        SwitchToDimension(initialDimension);
        rotationAxisADropdown.onValueChanged.AddListener(OnRotationAxesChanged);
        rotationAxisBDropdown.onValueChanged.AddListener(OnRotationAxesChanged);
        autoRotationButton.onClick.AddListener(ToggleAutomaticRotation);
        autoRotationSpeedSlider.SetValueWithoutNotify(autoRotationSpeedDegrees);
        autoRotationSpeedSlider.onValueChanged.AddListener(SetAutomaticRotationSpeed);
        RefreshAutomaticRotationControls();
    }

    private void PopulateDimensionDropdown()
    {
        dimensionDropdown.ClearOptions();
        List<string> options = new();
        for (int i = 3; i <= MAX_DIMENSION; i++)
        {
            options.Add(i.ToString());
        }
        dimensionDropdown.AddOptions(options);
        dimensionDropdown.SetValueWithoutNotify(initialDimension - 3);
    }

    private void PopulateDropdowns(int dimension)
    {
        translationAxisDropdown.ClearOptions();
        rotationAxisADropdown.ClearOptions();
        rotationAxisBDropdown.ClearOptions();

        List<string> options = new();
        for (int i = 1; i <= dimension; i++)
        {
            options.Add(i.ToString());
        }
        translationAxisDropdown.AddOptions(options);
        rotationAxisADropdown.AddOptions(options);
        rotationAxisBDropdown.AddOptions(options);

        translationAxisDropdown.SetValueWithoutNotify(options.Count - 1);
        rotationAxisADropdown.SetValueWithoutNotify(0);
        rotationAxisBDropdown.SetValueWithoutNotify(options.Count - 1);
        translationSlider.SetValueWithoutNotify(0);
    }

    // Update is called once per frame
    void Update()
    {
        bool dropdownOpen = dimensionDropdown.IsExpanded || translationAxisDropdown.IsExpanded ||
            rotationAxisADropdown.IsExpanded || rotationAxisBDropdown.IsExpanded;
        if (!dropdownOpen)
        {
            bool negative = (AllowKeyboardRotation && (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A))) || negativeRotateHeldDown;
            bool positive = (AllowKeyboardRotation && (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D))) || positiveRotateHeldDown;
            if (negative || positive)
            {
                SetAutomaticRotation(false);
                int direction = (positive ? 1 : 0) - (negative ? 1 : 0);
                if (direction != 0) { PerformRotation(direction * keySensitivity * Time.deltaTime); }
            }
            else if (IsAutoRotating && Application.isFocused)
            {
                PerformRotation(autoRotationSpeedDegrees * Mathf.Deg2Rad * Time.deltaTime);
            }
        }
        if (Input.GetAxis("Mouse ScrollWheel") != 0 &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
        {
            float moveDistance = Input.GetAxis("Mouse ScrollWheel") * scrollSensitivity * Time.deltaTime;
            Vector3 finalPos = mainCamera.transform.localPosition + Vector3.forward * moveDistance;
            if (finalPos.z < -2)
            {
                mainCamera.transform.localPosition = finalPos;
            }
        }
        if (AllowRandomizeShortcut && !dropdownOpen && Input.GetKeyDown(KeyCode.R))
        {
            RandomizeRotation();
        }
    }

    #region UI events
    public void OnDimensionDropdownChanged(int value)
    {
        int dimension = int.Parse(dimensionDropdown.options[dimensionDropdown.value].text);
        SwitchToDimension(dimension);
    }
    public void OnTranslationAxisChanged(int value)
    {
        translationSlider.SetValueWithoutNotify(nCubeController.Origin[value]);
    }

    public void OnTranslationSliderUp()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }
    #endregion

    private void SwitchToDimension(int dimension)
    {
        SetAutomaticRotation(false);
        ReleaseRotationButtons();
        nCubeController.SetupWithDimension(dimension);
        PopulateDropdowns(dimension);
        RefreshAutomaticRotationControls();
    }

    public void ResetForTutorial(int dimension, int axisA, int axisB, int translationAxis)
    {
        if (dimension < 3 || dimension > MAX_DIMENSION || axisA < 1 || axisA > dimension ||
            axisB < 1 || axisB > dimension || axisA == axisB || translationAxis < 1 || translationAxis > dimension)
            throw new System.ArgumentException("Tutorial dimensions and axes must define a valid rotation plane.");

        SwitchToDimension(dimension);
        dimensionDropdown.SetValueWithoutNotify(dimension - 3);
        rotationAxisADropdown.SetValueWithoutNotify(axisA - 1);
        rotationAxisBDropdown.SetValueWithoutNotify(axisB - 1);
        translationAxisDropdown.SetValueWithoutNotify(translationAxis - 1);
        SetAutomaticRotationSpeed(18);
        RefreshAutomaticRotationControls();
    }

    public void PerformTranslation(float amount)
    {
        nCubeController.SetTranslation(translationAxisDropdown.value + 1, amount);
        nCubeController.FindIntersection();
    }

    private void PerformRotation(float amount)
    {
        if (rotationAxisADropdown.value != rotationAxisBDropdown.value)
        {
            nCubeController.Rotate(rotationAxisADropdown.value + 1, rotationAxisBDropdown.value + 1, amount);
            nCubeController.FindIntersection();
        }
    }

    public void RandomizeRotation()
    {
        SetAutomaticRotation(false);
        nCubeController.RandomizeRotation();
        nCubeController.FindIntersection();
    }

    public void ResetTranslation()
    {
        nCubeController.ResetTranslation();
        nCubeController.FindIntersection();
        translationSlider.SetValueWithoutNotify(0);
    }

    public void ToggleAutomaticRotation() => SetAutomaticRotation(!IsAutoRotating);

    public void SetAutomaticRotation(bool playing)
    {
        playing = playing && rotationAxisADropdown.value != rotationAxisBDropdown.value;
        if (IsAutoRotating == playing) { return; }
        IsAutoRotating = playing;
        ReleaseRotationButtons();
        RefreshAutomaticRotationControls();
    }

    public void SetAutomaticRotationSpeed(float degreesPerSecond)
    {
        autoRotationSpeedDegrees = Mathf.Clamp(degreesPerSecond, 5, 60);
        autoRotationSpeedSlider.SetValueWithoutNotify(autoRotationSpeedDegrees);
        RefreshAutomaticRotationControls();
    }

    private void RefreshAutomaticRotationControls()
    {
        autoRotationButton.interactable = rotationAxisADropdown.value != rotationAxisBDropdown.value;
        autoRotationButtonLabel.text = IsAutoRotating ? "Pause rotation" : "Play rotation";
        autoRotationSpeedLabel.text = autoRotationSpeedDegrees.ToString("0",
            System.Globalization.CultureInfo.InvariantCulture) + "°/s";
    }

    private void OnRotationAxesChanged(int value)
    {
        ReleaseRotationButtons();
        if (rotationAxisADropdown.value == rotationAxisBDropdown.value) { SetAutomaticRotation(false); }
        RefreshAutomaticRotationControls();
    }

    private void ReleaseRotationButtons()
    {
        positiveRotateHeldDown = false;
        negativeRotateHeldDown = false;
    }

    private void OnDisable()
    {
        SetAutomaticRotation(false);
        ReleaseRotationButtons();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            SetAutomaticRotation(false);
            ReleaseRotationButtons();
        }
    }

    private void OnDestroy()
    {
        if (rotationAxisADropdown != null)
            rotationAxisADropdown.onValueChanged.RemoveListener(OnRotationAxesChanged);
        if (rotationAxisBDropdown != null)
            rotationAxisBDropdown.onValueChanged.RemoveListener(OnRotationAxesChanged);
        if (autoRotationButton != null)
            autoRotationButton.onClick.RemoveListener(ToggleAutomaticRotation);
        if (autoRotationSpeedSlider != null)
            autoRotationSpeedSlider.onValueChanged.RemoveListener(SetAutomaticRotationSpeed);
    }

    public void OnPositiveRotateButtonDown() { SetAutomaticRotation(false); positiveRotateHeldDown = true; }
    public void OnPositiveRotateButtonUp() { positiveRotateHeldDown = false; }
    public void OnNegativeRotateButtonDown() { SetAutomaticRotation(false); negativeRotateHeldDown = true; }
    public void OnNegativeRotateButtonUp() { negativeRotateHeldDown = false; }
}
