using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Phone layout: a tab bar that opens bottom sheets over a full-screen view. The tutorial
/// replaces the tab bar with one sheet that holds both the lesson and its control.
/// Landscape uses a side rail on the right and a floating card beside it instead.
/// </summary>
[DefaultExecutionOrder(200)]
public class ProjectionMobileLayout : MonoBehaviour
{
    [SerializeField] private CanvasScaler scaler;
    [SerializeField] private ProjectionTutorial tutorial;
    [SerializeField] private Camera sceneCamera;
    [SerializeField] private Button buttonTemplate;
    [SerializeField] private RectTransform intro;
    [SerializeField] private RectTransform badge;
    [SerializeField] private RectTransform tutorialCard;
    [SerializeField] private RectTransform startTutorial;
    [SerializeField] private RectTransform cubePanel;
    [SerializeField] private RectTransform rotationPanel;
    [SerializeField] private RectTransform translationPanel;
    [SerializeField] private RectTransform themeButton;
    [SerializeField] private RectTransform credit;
    [SerializeField] private TMP_Text orbitHelp;
    [SerializeField] private TMP_Text zoomHelp;
    [SerializeField] private RectTransform viewHeading;

    [Header("Icons")]
    [SerializeField] private Sprite viewIcon;
    [SerializeField] private Sprite cubeIcon;
    [SerializeField] private Sprite rotateIcon;
    [SerializeField] private Sprite moveIcon;
    [SerializeField] private Sprite guideIcon;
    [SerializeField] private Sprite lightIcon;
    [SerializeField] private Sprite darkIcon;
    [SerializeField] private Sprite arrowIcon;
    [SerializeField] private Sprite chevronIcon;
    [SerializeField] private Sprite checkIcon;

    private enum Page { View, Cube, Rotate, Move }

    // All sizes are in CSS pixels, so controls keep the same physical size on every phone.
    private const float Margin = 16;
    private const float Padding = 20;
    private const float ButtonSize = 44;
    private const float HeaderHeight = 68;
    private const float BarHeight = 64;
    private const float RailWidth = 76;
    private const float SheetOverhang = 24;

    private sealed class Tab
    {
        public RectTransform area;
        public Image pill;
        public Image icon;
        public TMP_Text label;
    }

    private struct RectState
    {
        public Vector2 anchorMin, anchorMax, pivot, position, size;
        public Vector3 scale;
    }

    private struct TextState
    {
        public string text;
        public float size, minSize, maxSize;
        public bool autoSize;
        public TextAlignmentOptions alignment;
    }

    // The desktop values of everything the phone layout changes, recorded on first use.
    private readonly Dictionary<RectTransform, RectState> desktopRects = new();
    private readonly Dictionary<RectTransform, (Vector2 position, Vector2 size)> desktopSizes = new();
    private readonly Dictionary<TMP_Text, TextState> desktopTexts = new();
    private readonly Dictionary<TMP_Text, string> desktopLabels = new();
    private readonly Dictionary<GameObject, bool> desktopActive = new();
    private readonly Dictionary<Image, (Sprite sprite, Image.Type type, float multiplier)> desktopImages = new();

    private readonly Tab[] tabs = new Tab[4];
    private ProjectionTheme theme;
    private Image bar;
    private Image barDivider;
    private Image guideButtonIcon;
    private Image themeButtonIcon;
    private Image negativeArrow;
    private Image positiveArrow;
    private CanvasScaler.ScaleMode desktopScaleMode;
    private float desktopScaleFactor;

    private Page page;
    private bool mobile;
    private bool layoutValid;
    private (int width, int height, Page page, bool lesson, int step, Vector4 safeArea) layoutKey;
    // Screen edges covered by a notch, rounded corners or the home indicator: CSS pixels from
    // the page, and UI units for the current layout. Both hold (top, right, bottom, left).
    private Vector4 safeArea;
    private float nextSafeAreaCheck;
    private float insetTop, insetRight, insetBottom, insetLeft;
    private bool badgeFits;
    // The cube's target center (x, y) and scale (z) in normalized screen space.
    private Vector3 targetFrame;
    private Vector3 currentFrame;

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern float GetPageDevicePixelRatio();

    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern float GetSafeAreaInset(int side);

    private static float PixelRatio => Mathf.Max(0.5f, GetPageDevicePixelRatio());

    private static Vector4 ReadSafeArea() => new Vector4(
        GetSafeAreaInset(0), GetSafeAreaInset(1), GetSafeAreaInset(2), GetSafeAreaInset(3));
#else
    private static float PixelRatio =>
        Application.isMobilePlatform && Screen.dpi > 0 ? Mathf.Max(1, Screen.dpi / 160) : 1;

    private static Vector4 ReadSafeArea()
    {
        Rect safe = Screen.safeArea;
        return new Vector4(Screen.height - safe.yMax, Screen.width - safe.xMax, safe.yMin, safe.xMin) / PixelRatio;
    }
#endif

    /// <summary>Whether the current screen should use the phone layout.</summary>
    public static bool IsMobile
    {
        get
        {
            float ratio = PixelRatio;
            float width = Screen.width / ratio;
            float height = Screen.height / ratio;
            return Application.isMobilePlatform || width < 750 || (height < 750 && width < 1000);
        }
    }

    private void Awake()
    {
        theme = GetComponent<ProjectionTheme>();
        desktopScaleMode = scaler.uiScaleMode;
        desktopScaleFactor = scaler.scaleFactor;

        bar = CreateImage("Mobile Tab Bar", transform);
        barDivider = CreateImage("Divider", bar.transform);
        barDivider.raycastTarget = false;
        Sprite[] icons = { viewIcon, cubeIcon, rotateIcon, moveIcon };
        TMP_Text labelTemplate = buttonTemplate.GetComponentInChildren<TMP_Text>(true);
        for (int i = 0; i < tabs.Length; i++)
        {
            Page tabPage = (Page)i;
            Image area = CreateImage(tabPage + " Tab", bar.transform);
            area.color = Color.clear;
            Button button = area.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => SelectPage(tabPage));

            Tab tab = new Tab { area = area.rectTransform };
            tab.pill = CreateImage("Pill", area.transform);
            tab.pill.raycastTarget = false;
            tab.icon = CreateImage("Icon", area.transform);
            tab.icon.sprite = icons[i];
            tab.icon.raycastTarget = false;
            tab.label = Instantiate(labelTemplate, area.transform, false);
            tab.label.name = "Label";
            tab.label.text = tabPage.ToString();
            tab.label.fontSize = 12;
            tab.label.alignment = TextAlignmentOptions.Center;
            tab.label.raycastTarget = false;
            tabs[i] = tab;
        }
        bar.gameObject.SetActive(false);

        guideButtonIcon = CreateImage("Guide Icon", startTutorial);
        guideButtonIcon.sprite = guideIcon;
        guideButtonIcon.raycastTarget = false;
        guideButtonIcon.gameObject.SetActive(false);
        themeButtonIcon = CreateImage("Theme Icon", themeButton);
        themeButtonIcon.raycastTarget = false;
        themeButtonIcon.gameObject.SetActive(false);
        negativeArrow = CreateArrow("Negative rotate");
        positiveArrow = CreateArrow("Positive rotate");
    }

    private Image CreateArrow(string buttonName)
    {
        Image arrow = CreateImage("Arrow Icon", Child(rotationPanel, buttonName));
        arrow.sprite = arrowIcon;
        arrow.raycastTarget = false;
        arrow.gameObject.SetActive(false);
        return arrow;
    }

    private void LateUpdate()
    {
        bool shouldUseMobile = IsMobile;
        if (shouldUseMobile != mobile)
        {
            mobile = shouldUseMobile;
            if (mobile) { EnterMobile(); }
            else { RestoreDesktop(); }
        }
        if (!mobile) { return; }

        bool lesson = tutorial.IsTutorialActive;
        // Finish the tutorial on the unobstructed view.
        if (lesson) { page = Page.View; }
        // The insets settle a moment after the phone turns, so keep checking them.
        if (Time.unscaledTime >= nextSafeAreaCheck)
        {
            safeArea = ReadSafeArea();
            nextSafeAreaCheck = Time.unscaledTime + 0.25f;
        }
        var key = (Screen.width, Screen.height, page, lesson, tutorial.CurrentStep, safeArea);
        bool snap = !layoutValid;
        if (!layoutValid || key != layoutKey)
        {
            layoutKey = key;
            layoutValid = true;
            ApplyLayout(lesson);
        }
        ApplyVisibility(lesson);
        ApplyColors();
        FrameCube(snap);
    }

    private void SelectPage(Page selected)
    {
        // Tapping the open tab again closes its sheet.
        page = selected == page ? Page.View : selected;
    }

    private void EnterMobile()
    {
        page = Page.View;
        layoutValid = false;
        // The lesson's control is drawn on top of the tutorial sheet.
        tutorialCard.SetAsFirstSibling();
        bar.transform.SetAsLastSibling();
        theme.SetMobileStyle(true);
        guideButtonIcon.gameObject.SetActive(true);
        themeButtonIcon.gameObject.SetActive(true);
        negativeArrow.gameObject.SetActive(true);
        positiveArrow.gameObject.SetActive(true);
        tutorial.RefreshPresentation();
    }

    #region Layout
    private void ApplyLayout(bool lesson)
    {
        float ratio = PixelRatio;
        float scale = ratio * Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) / ratio / 360, 0.75f, 1);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = scale;
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        bool landscape = width > height;
        // The scene fills the whole screen; only the controls keep clear of the insets.
        Vector4 inset = safeArea * ratio / scale;
        (insetTop, insetRight, insetBottom, insetLeft) = (inset.x, inset.y, inset.z, inset.w);

        RectTransform sheet = lesson ? tutorialCard : PagePanel(page);
        float sheetWidth = landscape ? 340 : Mathf.Min(width, 520);
        float lessonTop = 0;
        float sheetHeight = sheet == null ? 0
            : lesson ? LayoutLesson(sheetWidth, out lessonTop) : LayoutPanel(page, sheetWidth, false);

        // The part of the screen left for the cube.
        float left = 0;
        float right = width - insetRight;
        float bottom = 0;
        float sheetX, sheetTop, fit;
        if (landscape)
        {
            // Keep the tabs and panels on the right, within reach of the right thumb.
            right -= lesson ? 0 : RailWidth;
            float usableHeight = height - insetTop - insetBottom;
            fit = Mathf.Min(1, (usableHeight - 24) / Mathf.Max(1, sheetHeight));
            sheetX = right - 12 - sheetWidth * fit;
            sheetTop = insetBottom + (usableHeight + sheetHeight * fit) / 2;
            if (sheet != null)
            {
                Place(sheet, sheetX, sheetTop, sheetWidth, sheetHeight, false);
                right = sheetX;
            }
        }
        else
        {
            bottom = insetBottom + (lesson ? 0 : BarHeight);
            fit = Mathf.Min(1, (height - bottom - insetTop - HeaderHeight - 80) / Mathf.Max(1, sheetHeight));
            sheetX = (width - sheetWidth * fit) / 2;
            sheetTop = bottom + sheetHeight * fit;
            if (sheet != null)
            {
                // Run the sheet behind the tab bar and past the screen edge, so only its
                // top corners look rounded.
                Place(sheet, sheetX, sheetTop, sheetWidth, sheetTop / fit + SheetOverhang, false);
                bottom = sheetTop;
            }
        }
        if (sheet != null) { sheet.localScale = Vector3.one * fit; }
        if (lesson && LessonPanel() is RectTransform lessonPanel && lessonPanel != null)
        {
            float panelWidth = sheetWidth - 2 * Margin;
            float panelHeight = LayoutPanel(tutorial.IsMovementLesson ? Page.Move : Page.Rotate, panelWidth, true);
            Place(lessonPanel, sheetX + Margin * fit, sheetTop - lessonTop * fit, panelWidth, panelHeight, false);
            lessonPanel.localScale = Vector3.one * fit;
        }

        LayoutTabs(width, height, landscape);
        LayoutHeader(right, Mathf.Max(left, insetLeft) + Margin, lesson);
        if (!lesson && page == Page.View)
        {
            Place(orbitHelp.rectTransform, left, bottom + 34, right - left, 22, false);
            Style(orbitHelp, 13, TextAlignmentOptions.Center);
            SetLabel(orbitHelp, "Drag to orbit  \u00B7  Pinch to zoom");
            bottom += 34;
        }

        float top = height - insetTop - HeaderHeight;
        float frameWidth = right - left;
        float frameHeight = Mathf.Max(60, top - bottom);
        targetFrame = new Vector3((left + right) / width - 1, (bottom + top) / height - 1,
            Mathf.Min(frameHeight * 1.25f, frameWidth * 1.5f) / height);
    }

    private void LayoutTabs(float width, float height, bool landscape)
    {
        const float stripWidth = 520;
        // The bar's background runs to the screen edge; its tabs stay inside the safe area.
        float innerWidth = width - insetLeft - insetRight;
        float innerHeight = height - insetTop - insetBottom;
        float tabWidth = landscape ? RailWidth : Mathf.Min(innerWidth, stripWidth) / tabs.Length;
        float tabHeight = landscape ? Mathf.Min(72, innerHeight / tabs.Length) : BarHeight;
        if (landscape)
        {
            PlaceOwn(bar.rectTransform, width - insetRight - RailWidth, 0, RailWidth + insetRight, height);
            PlaceOwn(barDivider.rectTransform, 0, 0, 1, height);
        }
        else
        {
            float barHeight = BarHeight + insetBottom;
            PlaceOwn(bar.rectTransform, 0, barHeight - height, width, barHeight);
            PlaceOwn(barDivider.rectTransform, 0, 0, width, 1);
        }
        float startX = landscape ? 0 : insetLeft + (innerWidth - tabWidth * tabs.Length) / 2;
        float startY = landscape ? insetTop + (innerHeight - tabHeight * tabs.Length) / 2 : 0;
        for (int i = 0; i < tabs.Length; i++)
        {
            Tab tab = tabs[i];
            PlaceOwn(tab.area, startX + (landscape ? 0 : i * tabWidth),
                -startY - (landscape ? i * tabHeight : 0), tabWidth, tabHeight);
            float top = -(tabHeight - 50) / 2;
            PlaceOwn(tab.pill.rectTransform, (tabWidth - 56) / 2, top, 56, 30);
            PlaceOwn(tab.icon.rectTransform, (tabWidth - 22) / 2, top - 4, 22, 22);
            PlaceOwn(tab.label.rectTransform, 0, top - 32, tabWidth, 18);
        }
    }

    private void LayoutHeader(float width, float left, bool lesson)
    {
        const float guideWidth = 96;
        float themeX = width - Margin - ButtonSize;
        float guideX = themeX - 8 - guideWidth;
        float y = -insetTop;
        Place(themeButton, themeX, y - 12, ButtonSize, ButtonSize, true);
        PlaceOwn(themeButtonIcon.rectTransform, 11, -11, 22, 22);
        Show(themeButton.GetComponentInChildren<TMP_Text>(true).gameObject, false);

        Place(startTutorial, guideX, y - 12, guideWidth, ButtonSize, true);
        PlaceOwn(guideButtonIcon.rectTransform, 12, -11, 22, 22);
        TMP_Text guideLabel = startTutorial.GetComponentInChildren<TMP_Text>(true);
        Place(guideLabel.rectTransform, 40, 0, guideWidth - 48, ButtonSize, true);
        Style(guideLabel, 15, TextAlignmentOptions.Left);
        SetLabel(guideLabel, "Guide");

        float badgeWidth = Mathf.Min(200, (lesson ? themeX : guideX) - 8 - left);
        // Beside an open panel in landscape the badge may not have room; hide it there.
        badgeFits = badgeWidth >= 150;
        Place(badge, left, y - 16, badgeWidth, 36, true);
        TMP_Text badgeLabel = badge.GetComponentInChildren<TMP_Text>(true);
        Place(badgeLabel.rectTransform, 14, -6, badgeWidth - 28, 24, true);
        Style(badgeLabel, 12, TextAlignmentOptions.Left, 8);
    }

    /// <summary>Lays out the tutorial sheet and returns its height.</summary>
    private float LayoutLesson(float width, out float lessonTop)
    {
        float inner = width - 2 * Padding;
        Show(Child(tutorialCard, "Tutorial Heading").gameObject, false);

        float y = 12;
        PlaceText(tutorialCard, "Tutorial Progress", Padding, y, inner - 80, 36, 13);
        PlaceButton(tutorialCard, "Skip Tutorial", width - Padding - 64, y, 64, 36, 14, "Skip");
        y += 42;
        TMP_Text title = PlaceText(tutorialCard, "Tutorial Step Title", Padding, y, inner, 28, 20);
        Style(title, 20, TextAlignmentOptions.Left, 14);
        y += 34;
        TMP_Text description = Child(tutorialCard, "Tutorial Explanation").GetComponent<TMP_Text>();
        Style(description, 15, TextAlignmentOptions.TopLeft);
        float textHeight = Mathf.Ceil(description.GetPreferredValues(description.text, inner, 0).y);
        Place(description.rectTransform, Padding, -y, inner, textHeight, true);
        y += textHeight + 14;

        lessonTop = y;
        if (LessonPanel() != null)
        {
            y += LayoutPanel(tutorial.IsMovementLesson ? Page.Move : Page.Rotate, width - 2 * Margin, true) + 14;
        }

        float half = (inner - 12) / 2;
        bool hasBack = tutorial.CurrentStep > 0;
        PlaceButton(tutorialCard, "Tutorial Back", Padding, y, half, 48, 16);
        PlaceButton(tutorialCard, "Tutorial Next", hasBack ? Padding + half + 12 : Padding, y,
            hasBack ? half : inner, 48, 16);
        return y + 48 + Margin;
    }

    /// <summary>Lays out one control panel and returns its height.</summary>
    private float LayoutPanel(Page panelPage, float width, bool lesson)
    {
        switch (panelPage)
        {
            case Page.Cube: return LayoutCubePanel(width);
            case Page.Rotate: return LayoutRotationPanel(width, lesson);
            default: return LayoutTranslationPanel(width, lesson);
        }
    }

    private float LayoutCubePanel(float width)
    {
        float textWidth = width - 2 * Padding - 108;
        HideHeading(cubePanel, "Hypercube Settings");
        PlaceText(cubePanel, "Dimension", Padding, 16, textWidth, 26, 17);
        PlaceText(cubePanel, "Dimension Help", Padding, 44, textWidth, 18, 13);
        PlaceDropdown(Child(cubePanel, "Dimension dropdown"), width - Padding - 96, 16, 96);
        return 16 + 48 + Margin;
    }

    private float LayoutRotationPanel(float width, bool lesson)
    {
        float inner = width - 2 * Padding;
        HideHeading(rotationPanel, "Title");
        RectTransform axes = Child(rotationPanel, "Rotation");
        Show(axes.gameObject, !lesson);
        Show(Child(rotationPanel, "Hold button").gameObject, !lesson);
        Show(Child(rotationPanel, "Rotation Speed Label").gameObject, !lesson);
        Show(Child(rotationPanel, "Rotation Speed").gameObject, !lesson);
        Show(Child(rotationPanel, "Rotation Speed Readout").gameObject, !lesson);
        Show(Child(rotationPanel, "Randomize Rotation").gameObject, !lesson);

        float y = Margin;
        if (!lesson)
        {
            float half = (inner - 12) / 2;
            Place(axes, Padding, -y, inner, 70, true);
            PlaceText(axes, "Rotation Axis A", 0, 0, half, 18, 13);
            PlaceText(axes, "Rotation Axis B", half + 12, 0, half, 18, 13);
            PlaceDropdown(Child(axes, "AxisA Dropdown"), 0, 22, half);
            PlaceDropdown(Child(axes, "AxisB Dropdown"), half + 12, 22, half);
            y += 70 + 12;
        }
        PlaceArrowButton("Negative rotate", negativeArrow, Padding, y, true);
        PlaceButton(rotationPanel, "Automatic Rotation", Padding + 72, y, inner - 144, 50, 16);
        PlaceArrowButton("Positive rotate", positiveArrow, width - Padding - 64, y, false);
        y += 50;
        if (lesson) { return y + Margin; }

        TMP_Text hint = PlaceText(rotationPanel, "Hold button", Padding, y + 6, inner, 18, 13);
        Style(hint, 13, TextAlignmentOptions.Center);
        y += 30;
        SetLabel(PlaceText(rotationPanel, "Rotation Speed Label", Padding, y, 56, 44, 15), "Speed");
        PlaceSlider(Child(rotationPanel, "Rotation Speed"), Padding + 60, y, inner - 60 - 54);
        PlaceText(rotationPanel, "Rotation Speed Readout", width - Padding - 50, y, 50, 44, 15);
        y += 44 + 8;
        PlaceButton(rotationPanel, "Randomize Rotation", Padding, y, inner, 48, 16, "Randomize rotation");
        return y + 48 + Margin;
    }

    private float LayoutTranslationPanel(float width, bool lesson)
    {
        float inner = width - 2 * Padding;
        HideHeading(translationPanel, "Title");
        RectTransform axis = Child(translationPanel, "Translation Axis");
        Show(axis.gameObject, !lesson);
        Show(Child(translationPanel, "Translation").gameObject, !lesson);

        float y = Margin;
        if (!lesson)
        {
            PlaceText(translationPanel, "Translation", Padding, y, inner - 108, 48, 17);
            PlaceDropdown(axis, width - Padding - 96, y, 96);
            y += 48 + 12;
        }
        PlaceText(translationPanel, "Position", Padding, y, 120, 24, 15);
        PlaceText(translationPanel, "Position Readout", width - Padding - 100, y, 100, 24, 18);
        y += 28;
        PlaceSlider(Child(translationPanel, "Slider"), Padding, y, inner - 92);
        PlaceButton(translationPanel, "Reset translation", width - Padding - 80, y, 80, 44, 15, "Reset");
        return y + 44 + Margin;
    }

    private RectTransform PagePanel(Page panelPage)
    {
        switch (panelPage)
        {
            case Page.Cube: return cubePanel;
            case Page.Rotate: return rotationPanel;
            case Page.Move: return translationPanel;
            default: return null;
        }
    }

    private RectTransform LessonPanel()
    {
        return tutorial.IsMovementLesson ? translationPanel : tutorial.IsRotationLesson ? rotationPanel : null;
    }
    #endregion

    #region Every frame
    private void ApplyVisibility(bool lesson)
    {
        bool rotationLesson = lesson && tutorial.IsRotationLesson;
        bool movementLesson = lesson && tutorial.IsMovementLesson;
        intro.gameObject.SetActive(false);
        credit.gameObject.SetActive(false);
        viewHeading.gameObject.SetActive(false);
        zoomHelp.gameObject.SetActive(false);
        badge.gameObject.SetActive(badgeFits);
        bar.gameObject.SetActive(!lesson);
        startTutorial.gameObject.SetActive(!lesson);
        tutorialCard.gameObject.SetActive(lesson);
        orbitHelp.gameObject.SetActive(!lesson && page == Page.View);
        cubePanel.gameObject.SetActive(!lesson && page == Page.Cube);
        rotationPanel.gameObject.SetActive(rotationLesson || (!lesson && page == Page.Rotate));
        translationPanel.gameObject.SetActive(movementLesson || (!lesson && page == Page.Move));
    }

    private void ApplyColors()
    {
        Color accent = theme.GetColor(ProjectionTheme.ColorRole.Accent);
        Color secondary = theme.GetColor(ProjectionTheme.ColorRole.Secondary);
        Color primary = theme.GetColor(ProjectionTheme.ColorRole.Primary);
        Color surface = theme.GetColor(ProjectionTheme.ColorRole.Surface);
        surface.a = 1;
        bar.color = surface;
        barDivider.color = theme.GetColor(ProjectionTheme.ColorRole.Divider);
        for (int i = 0; i < tabs.Length; i++)
        {
            bool selected = (int)page == i;
            tabs[i].pill.sprite = theme.MobilePanelSprite;
            tabs[i].pill.type = Image.Type.Sliced;
            tabs[i].pill.color = selected ? theme.GetColor(ProjectionTheme.ColorRole.Badge) : Color.clear;
            tabs[i].icon.color = selected ? accent : secondary;
            tabs[i].label.color = selected ? accent : secondary;
        }
        guideButtonIcon.color = primary;
        themeButtonIcon.color = primary;
        negativeArrow.color = primary;
        positiveArrow.color = primary;
        themeButtonIcon.sprite = theme.IsLight ? darkIcon : lightIcon;
    }

    /// <summary>
    /// Centers the cube in the space the controls leave free. Shifting the projection keeps the
    /// scene drawn across the whole screen, so nothing behind a sheet is left blank.
    /// </summary>
    private void FrameCube(bool snap)
    {
        currentFrame = snap ? targetFrame
            : Vector3.Lerp(currentFrame, targetFrame, 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime));
        sceneCamera.ResetProjectionMatrix();
        Matrix4x4 projection = sceneCamera.projectionMatrix;
        projection.m00 *= currentFrame.z;
        projection.m11 *= currentFrame.z;
        projection.m02 = -currentFrame.x;
        projection.m12 = -currentFrame.y;
        sceneCamera.projectionMatrix = projection;
    }
    #endregion

    #region Building blocks
    private static Image CreateImage(string name, Transform parent)
    {
        GameObject created = new GameObject(name, typeof(RectTransform), typeof(Image));
        created.layer = parent.gameObject.layer;
        created.transform.SetParent(parent, false);
        return created.GetComponent<Image>();
    }

    private static RectTransform Child(RectTransform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child == null)
        {
            throw new MissingReferenceException($"The phone layout needs \"{childName}\" in \"{parent.name}\".");
        }
        return (RectTransform)child;
    }

    /// <summary>Positions a rect by its top-left corner, without recording a desktop value.</summary>
    private static void PlaceOwn(RectTransform rect, float x, float y, float width, float height, bool fromTop = true)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, fromTop ? 1 : 0);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        rect.localScale = Vector3.one;
    }

    private void Place(RectTransform rect, float x, float y, float width, float height, bool fromTop)
    {
        if (!desktopRects.ContainsKey(rect))
        {
            desktopRects.Add(rect, new RectState
            {
                anchorMin = rect.anchorMin, anchorMax = rect.anchorMax, pivot = rect.pivot,
                position = rect.anchoredPosition, size = rect.sizeDelta, scale = rect.localScale
            });
        }
        PlaceOwn(rect, x, y, width, height, fromTop);
    }

    /// <summary>Changes only size and position, for rects whose anchors a control drives itself.</summary>
    private void Resize(RectTransform rect, Vector2 position, Vector2 size)
    {
        desktopSizes.TryAdd(rect, (rect.anchoredPosition, rect.sizeDelta));
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private void Show(GameObject target, bool visible)
    {
        desktopActive.TryAdd(target, target.activeSelf);
        target.SetActive(visible);
    }

    private void HideHeading(RectTransform panel, string title)
    {
        Show(Child(panel, title).gameObject, false);
        Show(Child(panel, "Section Divider").gameObject, false);
    }

    /// <summary>Sets the font size, shrinking to fit one line when a smaller minimum is given.</summary>
    private void Style(TMP_Text text, float size, TextAlignmentOptions alignment, float minSize = 0)
    {
        if (!desktopTexts.ContainsKey(text))
        {
            desktopTexts.Add(text, new TextState
            {
                size = text.fontSize, minSize = text.fontSizeMin, maxSize = text.fontSizeMax,
                autoSize = text.enableAutoSizing, alignment = text.alignment
            });
        }
        text.alignment = alignment;
        text.enableAutoSizing = minSize > 0;
        if (minSize > 0)
        {
            text.fontSizeMin = minSize;
            text.fontSizeMax = size;
        }
        else { text.fontSize = size; }
    }

    private void SetLabel(TMP_Text text, string label)
    {
        desktopLabels.TryAdd(text, text.text);
        text.text = label;
    }

    private TMP_Text PlaceText(RectTransform parent, string childName, float x, float y,
        float width, float height, float size)
    {
        TMP_Text text = Child(parent, childName).GetComponent<TMP_Text>();
        Place(text.rectTransform, x, -y, width, height, true);
        Style(text, size, text.alignment);
        return text;
    }

    private void PlaceButton(RectTransform parent, string childName, float x, float y,
        float width, float height, float size, string label = null)
    {
        RectTransform button = Child(parent, childName);
        Place(button, x, -y, width, height, true);
        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        Style(text, size, text.alignment);
        if (label != null) { SetLabel(text, label); }
    }

    private void PlaceArrowButton(string childName, Image arrow, float x, float y, bool pointsLeft)
    {
        RectTransform button = Child(rotationPanel, childName);
        Place(button, x, -y, 64, 50, true);
        Show(button.GetComponentInChildren<TMP_Text>(true).gameObject, false);
        RectTransform rect = arrow.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(22, 22);
        rect.localScale = new Vector3(pointsLeft ? -1 : 1, 1, 1);
    }

    private void SetSprite(RectTransform target, Sprite sprite, Image.Type type)
    {
        Image image = target.GetComponent<Image>();
        desktopImages.TryAdd(image, (image.sprite, image.type, image.pixelsPerUnitMultiplier));
        image.sprite = sprite;
        image.type = type;
        image.pixelsPerUnitMultiplier = 1;
    }

    private void PlaceDropdown(RectTransform dropdown, float x, float y, float width)
    {
        const float itemHeight = 44;
        Place(dropdown, x, -y, width, 48, true);
        RectTransform content = Child(dropdown, "Template/Viewport/Content");
        RectTransform item = Child(content, "Item");
        Resize(content, content.anchoredPosition, new Vector2(content.sizeDelta.x, itemHeight));
        Resize(item, item.anchoredPosition, new Vector2(item.sizeDelta.x, itemHeight));
        RectTransform scrollbar = Child(dropdown, "Template/Scrollbar");
        Resize(scrollbar, new Vector2(-5, scrollbar.anchoredPosition.y), new Vector2(4, scrollbar.sizeDelta.y));
        // The built-in arrow and check mark are black, which disappears on the dark theme.
        RectTransform arrow = Child(dropdown, "Arrow");
        Resize(arrow, new Vector2(-18, 0), new Vector2(18, 18));
        SetSprite(arrow, chevronIcon, Image.Type.Simple);
        RectTransform checkMark = Child(item, "Item Checkmark");
        Resize(checkMark, new Vector2(15, 0), new Vector2(16, 16));
        SetSprite(checkMark, checkIcon, Image.Type.Simple);
        RectTransform itemLabel = Child(item, "Item Label");
        Resize(itemLabel, new Vector2(12, 0), new Vector2(-34, 0));
    }

    private void PlaceSlider(RectTransform slider, float x, float y, float width)
    {
        const float handleSize = 28;
        const float trackHeight = 6;
        Place(slider, x, -y, width, ButtonSize, true);
        Resize(Child(slider, "Background"), Vector2.zero, new Vector2(0, trackHeight));
        Resize(Child(slider, "Fill Area"), Vector2.zero, new Vector2(-handleSize, trackHeight));
        Resize(Child(slider, "Fill Area/Fill"), Vector2.zero, new Vector2(handleSize, 0));
        Resize(Child(slider, "Handle Slide Area"), Vector2.zero, new Vector2(-handleSize, handleSize));
        RectTransform handle = Child(slider, "Handle Slide Area/Handle");
        Resize(handle, Vector2.zero, new Vector2(handleSize, 0));
        SetSprite(handle, theme.MobilePanelSprite, Image.Type.Sliced);
    }
    #endregion

    private void RestoreDesktop()
    {
        scaler.uiScaleMode = desktopScaleMode;
        scaler.scaleFactor = desktopScaleFactor;
        sceneCamera.ResetProjectionMatrix();
        foreach (var (rect, state) in desktopRects)
        {
            rect.anchorMin = state.anchorMin;
            rect.anchorMax = state.anchorMax;
            rect.pivot = state.pivot;
            rect.anchoredPosition = state.position;
            rect.sizeDelta = state.size;
            rect.localScale = state.scale;
        }
        foreach (var (rect, state) in desktopSizes)
        {
            rect.anchoredPosition = state.position;
            rect.sizeDelta = state.size;
        }
        foreach (var (text, state) in desktopTexts)
        {
            text.enableAutoSizing = state.autoSize;
            text.fontSizeMin = state.minSize;
            text.fontSizeMax = state.maxSize;
            text.fontSize = state.size;
            text.alignment = state.alignment;
        }
        foreach (var (text, label) in desktopLabels) { text.text = label; }
        foreach (var (target, active) in desktopActive) { target.SetActive(active); }
        foreach (var (image, state) in desktopImages)
        {
            image.sprite = state.sprite;
            image.type = state.type;
            image.pixelsPerUnitMultiplier = state.multiplier;
        }
        bar.gameObject.SetActive(false);
        guideButtonIcon.gameObject.SetActive(false);
        themeButtonIcon.gameObject.SetActive(false);
        negativeArrow.gameObject.SetActive(false);
        positiveArrow.gameObject.SetActive(false);
        intro.gameObject.SetActive(true);
        credit.gameObject.SetActive(true);
        theme.SetMobileStyle(false);
        tutorial.RefreshPresentation();
    }
}
