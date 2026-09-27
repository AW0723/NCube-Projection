using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InputManager : MonoBehaviour
{
    public NCubeController nCubeController;
    public GameObject mainCamera;
    public int initialDimension = 7;

    // Cube settings
    public TMP_Dropdown dimensionDropdown;

    // Translation
    public TMP_Dropdown translationAxisDropdown;
    public Slider translationSlider;

    // Rotation
    public GameObject rotationParent;
    public TMP_Dropdown rotationAxisADropdown;
    public TMP_Dropdown rotationAxisBDropdown;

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
        if ((!dropdownOpen && (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A))) || negativeRotateHeldDown)
        {
            PerformRotation(-keySensitivity * Time.deltaTime);
        }
        if ((!dropdownOpen && (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D))) || positiveRotateHeldDown)
        {
            PerformRotation(keySensitivity * Time.deltaTime);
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
        if (!dropdownOpen && Input.GetKeyDown(KeyCode.R))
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
        ReleaseRotationButtons();
        nCubeController.SetupWithDimension(dimension);
        PopulateDropdowns(dimension);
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
        nCubeController.RandomizeRotation();
        nCubeController.FindIntersection();
    }

    public void ResetTranslation()
    {
        nCubeController.ResetTranslation();
        nCubeController.FindIntersection();
        translationSlider.SetValueWithoutNotify(0);
    }

    private void OnRotationAxesChanged(int value) => ReleaseRotationButtons();

    private void ReleaseRotationButtons()
    {
        positiveRotateHeldDown = false;
        negativeRotateHeldDown = false;
    }

    private void OnDisable() => ReleaseRotationButtons();

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) { ReleaseRotationButtons(); }
    }

    private void OnDestroy()
    {
        if (rotationAxisADropdown != null)
            rotationAxisADropdown.onValueChanged.RemoveListener(OnRotationAxesChanged);
        if (rotationAxisBDropdown != null)
            rotationAxisBDropdown.onValueChanged.RemoveListener(OnRotationAxesChanged);
    }

    public void OnPositiveRotateButtonDown() { positiveRotateHeldDown = true; }
    public void OnPositiveRotateButtonUp() { positiveRotateHeldDown = false; }
    public void OnNegativeRotateButtonDown() { negativeRotateHeldDown = true; }
    public void OnNegativeRotateButtonUp() { negativeRotateHeldDown = false; }
}
