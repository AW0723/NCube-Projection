using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Compact, touch-sized controls for narrow WebGL and mobile screens.</summary>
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

    private enum Page { View, Guide, Cube, Rotate, Move }
    private readonly string[] pageNames = { "View", "Guide", "Cube", "Rotate", "Move" };
    private readonly RectTransform[] panels = new RectTransform[3];
    private readonly RectTransform[] movable = new RectTransform[11];
    private Layout[] original;
    private Button[] tabs;
    private TMP_Text[] tabLabels;
    private Image[] tabImages;
    private Image templateImage;
    private TMP_Text templateLabel;
    private string originalOrbitHelp;
    private string originalZoomHelp;
    private CanvasScaler.ScaleMode originalScaleMode;
    private float originalScaleFactor;
    private Rect originalCameraRect;
    private Vector3 originalCameraPosition;
    private Page selectedPage;
    private bool mobile;
    private int lastWidth = -1;
    private int lastHeight = -1;
    private int lastStep = -1;
    private bool lastTutorialActive;

    private struct Layout
    {
        public Vector2 anchorMin, anchorMax, pivot, position, size;
        public Vector3 scale;
        public Layout(RectTransform rect)
        {
            anchorMin = rect.anchorMin;
            anchorMax = rect.anchorMax;
            pivot = rect.pivot;
            position = rect.anchoredPosition;
            size = rect.sizeDelta;
            scale = rect.localScale;
        }
        public void Restore(RectTransform rect)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localScale = scale;
        }
    }

    private void Awake()
    {
        panels[0] = cubePanel;
        panels[1] = rotationPanel;
        panels[2] = translationPanel;
        movable[0] = badge;
        movable[1] = tutorialCard;
        movable[2] = startTutorial;
        movable[3] = cubePanel;
        movable[4] = rotationPanel;
        movable[5] = translationPanel;
        movable[6] = themeButton;
        movable[7] = credit;
        movable[8] = (RectTransform)orbitHelp.transform;
        movable[9] = (RectTransform)zoomHelp.transform;
        movable[10] = viewHeading;
        original = new Layout[movable.Length];
        for (int i = 0; i < movable.Length; i++) { original[i] = new Layout(movable[i]); }
        originalOrbitHelp = orbitHelp.text;
        originalZoomHelp = zoomHelp.text;
        originalScaleMode = scaler.uiScaleMode;
        originalScaleFactor = scaler.scaleFactor;
        originalCameraRect = sceneCamera.rect;
        originalCameraPosition = sceneCamera.transform.localPosition;
        templateImage = buttonTemplate.GetComponent<Image>();
        templateLabel = buttonTemplate.GetComponentInChildren<TMP_Text>();
        tabs = new Button[pageNames.Length];
        tabLabels = new TMP_Text[tabs.Length];
        tabImages = new Image[tabs.Length];
        for (int i = 0; i < tabs.Length; i++)
        {
            int page = i;
            Button tab = Instantiate(buttonTemplate, transform, false);
            tab.name = "Mobile " + pageNames[i];
            tab.onClick.RemoveAllListeners();
            tab.onClick.AddListener(() => SelectPage((Page)page));
            tabs[i] = tab;
            tabLabels[i] = tab.GetComponentInChildren<TMP_Text>();
            tabImages[i] = tab.GetComponent<Image>();
            tab.gameObject.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        bool shouldUseMobile = Screen.width < 750 ||
            (Screen.height < 750 && Screen.width < 1000) || Application.isMobilePlatform;
        bool tutorialChanged = tutorial.IsTutorialActive != lastTutorialActive ||
            (tutorial.IsTutorialActive && tutorial.CurrentStep != lastStep);
        if (shouldUseMobile != mobile)
        {
            mobile = shouldUseMobile;
            if (!mobile) { RestoreDesktop(); }
            lastWidth = -1;
        }
        if (!mobile) { return; }
        if (tutorialChanged)
        {
            selectedPage = tutorial.IsTutorialActive ? Page.Guide : Page.View;
            lastStep = tutorial.CurrentStep;
            lastTutorialActive = tutorial.IsTutorialActive;
        }
        if (Screen.width != lastWidth || Screen.height != lastHeight)
        {
            ApplyMobileGeometry();
            lastWidth = Screen.width;
            lastHeight = Screen.height;
        }
        ApplyMobileVisibility();
    }

    private void SelectPage(Page page)
    {
        if (page == Page.Guide && !tutorial.IsTutorialActive) { tutorial.BeginTutorial(); }
        selectedPage = page;
        ApplyMobileVisibility();
    }

    private void ApplyMobileGeometry()
    {
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = Mathf.Clamp(Mathf.Min(Screen.width / 400f, Screen.height / 700f), 0.7f, 1f);
        float width = Screen.width / scaler.scaleFactor;
        float height = Screen.height / scaler.scaleFactor;
        float cardWidth = Mathf.Min(360, width - 32);
        Place(badge, 16, -16, cardWidth, 40, true);
        if (Screen.width > Screen.height)
        {
            Place(tutorialCard, 16, -68, cardWidth, 324, true);
        }
        else
        {
            // Keep the lesson beside the controls and reserve room for the cube above it.
            float guideScale = Mathf.Clamp((height - 328) / 324, 0.45f, 1);
            Place(tutorialCard, (width - cardWidth * guideScale) / 2,
                128 + 324 * guideScale, cardWidth, 324, false);
            tutorialCard.localScale = Vector3.one * guideScale;
        }
        Place(startTutorial, 16, -126, cardWidth, 44, true);
        Place(themeButton, 16, 58, width - 32, 42, false);

        float tabWidth = (width - 32) / tabs.Length;
        for (int i = 0; i < tabs.Length; i++)
            Place((RectTransform)tabs[i].transform, 16 + i * tabWidth, 116,
                tabWidth - 4, 44, false);

        for (int i = 0; i < panels.Length; i++)
        {
            RectTransform panel = panels[i];
            float panelWidth = original[i + 3].size.x;
            float panelHeight = original[i + 3].size.y;
            float panelScale = Mathf.Min(1, (height - 196) / panelHeight);
            panelScale = Mathf.Max(0.55f, panelScale);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.zero;
            panel.sizeDelta = new Vector2(panelWidth, panelHeight);
            panel.localScale = Vector3.one * panelScale;
            panel.anchoredPosition = new Vector2(Screen.width > Screen.height
                ? 16 : (width - panelWidth * panelScale) / 2, 128);
        }
        orbitHelp.text = "DRAG  Orbit view";
        zoomHelp.text = "PINCH  Zoom";
        Place((RectTransform)orbitHelp.transform, 16, -68, width - 32, 20, true);
        Place((RectTransform)zoomHelp.transform, 16, -92, width - 32, 20, true);
        Place(viewHeading, 16, -116, width - 32, 20, true);
        if (sceneCamera.transform.localPosition.z > -6.5f)
        {
            Vector3 position = sceneCamera.transform.localPosition;
            position.z = -6.5f;
            sceneCamera.transform.localPosition = position;
        }
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height, bool fromTop)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, fromTop ? 1 : 0);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        rect.localScale = Vector3.one;
    }

    private void ApplyMobileVisibility()
    {
        bool lesson = tutorial.IsTutorialActive;
        int step = tutorial.CurrentStep;
        intro.gameObject.SetActive(false);
        credit.gameObject.SetActive(false);
        badge.gameObject.SetActive(true);
        orbitHelp.gameObject.SetActive(!lesson);
        zoomHelp.gameObject.SetActive(!lesson);
        viewHeading.gameObject.SetActive(false);
        tutorialCard.gameObject.SetActive(lesson && selectedPage == Page.Guide);
        startTutorial.gameObject.SetActive(false);
        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i].gameObject.SetActive(true);
            bool allowed = !lesson || step == 4 || i <= 1 ||
                (i == 3 && tutorial.IsRotationLesson) || (i == 4 && tutorial.IsMovementLesson);
            tabs[i].interactable = allowed;
            tabLabels[i].text = (selectedPage == (Page)i ? "> " : "") + pageNames[i];
            tabImages[i].color = templateImage.color;
            tabLabels[i].color = templateLabel.color;
        }
        cubePanel.gameObject.SetActive(selectedPage == Page.Cube && (!lesson || step == 4));
        rotationPanel.gameObject.SetActive(selectedPage == Page.Rotate &&
            (!lesson || tutorial.IsRotationLesson || step == 4));
        translationPanel.gameObject.SetActive(selectedPage == Page.Move &&
            (!lesson || tutorial.IsMovementLesson || step == 4));

        float covered = selectedPage == Page.Cube ? 144 :
            selectedPage == Page.Rotate ? 412 : selectedPage == Page.Move ? 208 : 0;
        if (selectedPage != Page.View)
        {
            float height = Screen.height / scaler.scaleFactor;
            float panelScale = Mathf.Max(0.55f, Mathf.Min(1, (height - 196) / covered));
            covered = 128 + covered * panelScale;
        }
        if (Screen.width > Screen.height)
        {
            float panelWidth = selectedPage == Page.Guide && lesson ? 360 :
                selectedPage == Page.Cube ? original[3].size.x :
                selectedPage == Page.Rotate ? original[4].size.x :
                selectedPage == Page.Move ? original[5].size.x : 0;
            float panelHeight = selectedPage == Page.Guide && lesson ? 324 :
                selectedPage == Page.Cube ? original[3].size.y :
                selectedPage == Page.Rotate ? original[4].size.y :
                selectedPage == Page.Move ? original[5].size.y : 0;
            float panelScale = panelHeight > 0 ? Mathf.Max(0.55f,
                Mathf.Min(1, (Screen.height / scaler.scaleFactor - 196) / panelHeight)) : 1;
            float left = panelWidth > 0 ?
                Mathf.Clamp((32 + panelWidth * panelScale) * scaler.scaleFactor / Screen.width, 0, 0.7f) : 0;
            float bottom = 116 * scaler.scaleFactor / Screen.height;
            sceneCamera.rect = new Rect(left, bottom, 1 - left, 1 - bottom);
        }
        else if (lesson && selectedPage == Page.Guide)
        {
            float bottom = Mathf.Clamp(tutorialCard.anchoredPosition.y * scaler.scaleFactor /
                Screen.height, 0, 0.85f);
            sceneCamera.rect = new Rect(0, bottom, 1, 1 - bottom);
        }
        else
        {
            float bottom = Mathf.Clamp(covered * scaler.scaleFactor / Screen.height, 0, 0.85f);
            sceneCamera.rect = new Rect(0, bottom, 1, 1 - bottom);
        }
    }

    private void RestoreDesktop()
    {
        scaler.uiScaleMode = originalScaleMode;
        scaler.scaleFactor = originalScaleFactor;
        sceneCamera.rect = originalCameraRect;
        if (sceneCamera.transform.localPosition.z == -6.5f)
            sceneCamera.transform.localPosition = originalCameraPosition;
        for (int i = 0; i < movable.Length; i++) { original[i].Restore(movable[i]); }
        orbitHelp.text = originalOrbitHelp;
        zoomHelp.text = originalZoomHelp;
        intro.gameObject.SetActive(true);
        credit.gameObject.SetActive(true);
        for (int i = 0; i < tabs.Length; i++) { tabs[i].gameObject.SetActive(false); }
        tutorial.RefreshPresentation();
    }
}
