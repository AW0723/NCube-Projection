using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Switches the UI and visualization together without modifying material assets.</summary>
public class ProjectionTheme : MonoBehaviour
{
    public enum ColorRole { Primary, Secondary, Accent, Surface, Field, Divider, Badge, OnAccent }

    [Serializable]
    public struct GraphicBinding
    {
        public Graphic graphic;
        public ColorRole role;
    }

    private const string PreferenceKey = "NCube.LightTheme";

    [SerializeField] private GraphicBinding[] graphics;
    [SerializeField] private Button themeButton;
    [SerializeField] private TMP_Text themeButtonLabel;
    [SerializeField] private Camera sceneCamera;
    [SerializeField] private ProjectionHUD hud;
    [SerializeField] private LineRenderer cubeLineSource;
    [SerializeField] private Renderer cubeSurfaceSource;
    [SerializeField] private Transform gridRoot;
    [SerializeField] private Material gridLineMaterial;

    private Selectable[] controls;
    private TMP_Dropdown[] dropdowns;
    private Material cubeLines;
    private Material cubeSurface;
    private Material gridLines;
    private Image[] themedImages;
    private Sprite[] originalSprites;
    private Image.Type[] originalImageTypes;
    private Sprite lightPanelSprite;
    private bool initialized;

    public bool IsLight { get; private set; }

    private static readonly Color[] DarkPalette =
    {
        new Color32(238, 237, 233, 255), // Primary
        new Color32(171, 171, 167, 255), // Secondary
        new Color32(164, 196, 229, 255), // Accent
        new Color32(34, 35, 36, 250),    // Surface
        new Color32(47, 48, 49, 255),    // Field
        new Color32(67, 68, 68, 255),    // Divider
        new Color32(42, 54, 69, 148),    // Badge
        new Color32(28, 40, 55, 255)     // OnAccent
    };

    private static readonly Color[] LightPalette =
    {
        new Color32(43, 44, 44, 255),
        new Color32(103, 104, 101, 255),
        new Color32(102, 84, 64, 255),
        new Color32(255, 254, 251, 250),
        new Color32(235, 234, 229, 255),
        new Color32(212, 211, 204, 255),
        new Color32(235, 229, 217, 255),
        Color.white
    };

    private void Awake()
    {
        IsLight = PlayerPrefs.GetInt(PreferenceKey, 0) == 1;
        controls = GetComponentsInChildren<Selectable>(true);
        dropdowns = GetComponentsInChildren<TMP_Dropdown>(true);
        themedImages = new Image[graphics.Length];
        originalSprites = new Sprite[graphics.Length];
        originalImageTypes = new Image.Type[graphics.Length];
        for (int i = 0; i < graphics.Length; i++)
        {
            Image image = graphics[i].graphic as Image;
            ColorRole role = graphics[i].role;
            if (image == null || !(role == ColorRole.Surface || role == ColorRole.Field ||
                role == ColorRole.Divider || role == ColorRole.Badge || image.GetComponent<Button>() != null))
                continue;
            themedImages[i] = image;
            originalSprites[i] = image.sprite;
            originalImageTypes[i] = image.type;
        }
        lightPanelSprite = CreateLightPanelSprite();
        themeButton.onClick.AddListener(ToggleTheme);
    }

    private void LateUpdate()
    {
        if (initialized) { return; }

        // Wait until all Start/Update methods have built the grid and first cube.
        // These are the instances already shared by the drawing code and its pooled renderers.
        cubeLines = cubeLineSource.material;
        cubeSurface = cubeSurfaceSource.material;
        gridLines = new Material(gridLineMaterial);
        foreach (LineRenderer line in gridRoot.GetComponentsInChildren<LineRenderer>())
        {
            line.sharedMaterial = gridLines;
        }

        initialized = true;
        ApplyTheme();
    }

    public void ToggleTheme() => SetLightTheme(!IsLight);

    public void SetLightTheme(bool light)
    {
        if (IsLight == light) { return; }
        IsLight = light;
        if (initialized) { ApplyTheme(); }
        PlayerPrefs.SetInt(PreferenceKey, light ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void ApplyTheme()
    {
        // Dropdown lists clone their templates; close a list before restyling its template.
        foreach (TMP_Dropdown dropdown in dropdowns) { dropdown.Hide(); }

        Color[] palette = IsLight ? LightPalette : DarkPalette;
        foreach (GraphicBinding binding in graphics)
        {
            if (binding.graphic != null) { binding.graphic.color = palette[(int)binding.role]; }
        }

        // Unity's built-in UI sprite has a gray fill; use a white rounded sprite
        // so the light palette renders its actual surface and control colors.
        for (int i = 0; i < themedImages.Length; i++)
        {
            if (themedImages[i] == null) { continue; }
            themedImages[i].sprite = IsLight ? lightPanelSprite : originalSprites[i];
            themedImages[i].type = IsLight ? Image.Type.Sliced : originalImageTypes[i];
        }

        foreach (Selectable control in controls)
        {
            ColorBlock colors = control.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = IsLight
                ? new Color32(235, 229, 217, 255) : new Color32(216, 231, 247, 255);
            colors.pressedColor = IsLight
                ? new Color32(210, 200, 181, 255) : new Color32(146, 174, 205, 255);
            colors.selectedColor = IsLight
                ? new Color32(242, 237, 227, 255) : new Color32(229, 239, 250, 255);
            colors.disabledColor = IsLight
                ? new Color32(190, 190, 183, 160) : new Color32(126, 126, 120, 115);
            control.colors = colors;
        }

        sceneCamera.backgroundColor = IsLight
            ? new Color32(246, 245, 242, 255) : new Color32(23, 24, 25, 255);
        cubeLines.color = IsLight ? new Color32(77, 80, 82, 255) : new Color32(174, 195, 218, 255);
        Color surface = IsLight ? new Color32(160, 164, 163, 219) : new Color32(119, 117, 110, 219);
        if (cubeSurface.HasProperty("_BaseColor")) { cubeSurface.SetColor("_BaseColor", surface); }
        if (cubeSurface.HasProperty("_Color")) { cubeSurface.SetColor("_Color", surface); }
        gridLines.color = IsLight ? new Color32(165, 165, 157, 87) : new Color32(96, 97, 94, 87);

        hud.SetThemeColors(palette[(int)ColorRole.Secondary], IsLight
            ? new Color32(143, 91, 43, 255) : new Color32(218, 179, 130, 255));
        themeButtonLabel.text = IsLight ? "Switch to dark theme" : "Switch to light theme";
    }

    private static Sprite CreateLightPanelSprite()
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Light theme panel",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x - 15.5f) - 9.5f, 0);
                float dy = Mathf.Max(Mathf.Abs(y - 15.5f) - 9.5f, 0);
                pixels[y * size + x] = new Color(1, 1, 1,
                    Mathf.Clamp01(6.5f - Mathf.Sqrt(dx * dx + dy * dy)));
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
            100, 0, SpriteMeshType.FullRect, new Vector4(8, 8, 8, 8));
    }

    private void OnDestroy()
    {
        if (themeButton != null) { themeButton.onClick.RemoveListener(ToggleTheme); }
        if (gridLines != null) { Destroy(gridLines); }
        if (lightPanelSprite != null)
        {
            Destroy(lightPanelSprite.texture);
            Destroy(lightPanelSprite);
        }
    }
}
