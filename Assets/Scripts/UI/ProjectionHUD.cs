using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Live context for the scene's existing projection controls.</summary>
public class ProjectionHUD : MonoBehaviour
{
    [SerializeField] private InputManager input;
    [SerializeField] private TMP_Text projectionLabel;
    [SerializeField] private TMP_Text positionLabel;
    [SerializeField] private TMP_Text rotationHint;
    [SerializeField] private Button negativeRotation;
    [SerializeField] private Button positiveRotation;

    private int previousDimension = -1;
    private int previousAxisA = -1;
    private int previousAxisB = -1;
    private bool previousAutoRotating;
    private float previousPosition = float.NaN;
    private Color secondaryColor = new Color32(171, 171, 167, 255);
    private Color warningColor = new Color32(218, 179, 130, 255);

    public void SetThemeColors(Color secondary, Color warning)
    {
        secondaryColor = secondary;
        warningColor = warning;
        if (input != null)
        {
            rotationHint.color = input.rotationAxisADropdown.value != input.rotationAxisBDropdown.value
                ? secondaryColor : warningColor;
        }
    }

    private void LateUpdate()
    {
        if (input == null) { return; }

        int dimension = input.dimensionDropdown.value + 3;
        if (dimension != previousDimension)
        {
            previousDimension = dimension;
            projectionLabel.text = $"{dimension}D HYPERCUBE  /  3D SLICE";
        }

        float position = input.translationSlider.value;
        if (position != previousPosition)
        {
            previousPosition = position;
            positionLabel.text = position.ToString("+0.00;-0.00;0.00", System.Globalization.CultureInfo.InvariantCulture);
        }

        int axisA = input.rotationAxisADropdown.value;
        int axisB = input.rotationAxisBDropdown.value;
        if (axisA != previousAxisA || axisB != previousAxisB || input.IsAutoRotating != previousAutoRotating)
        {
            previousAxisA = axisA;
            previousAxisB = axisB;
            previousAutoRotating = input.IsAutoRotating;
            bool validPlane = axisA != axisB;
            negativeRotation.interactable = validPlane;
            positiveRotation.interactable = validPlane;
            rotationHint.text = validPlane
                ? (input.IsAutoRotating ? "Rotating in the selected plane." : "Hold a direction to rotate in this plane.")
                : "Choose two different axes to rotate.";
            rotationHint.color = validPlane ? secondaryColor : warningColor;
        }
    }
}
