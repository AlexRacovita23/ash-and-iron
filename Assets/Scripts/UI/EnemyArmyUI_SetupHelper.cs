using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Helper script to automatically create the enemy army inspector UI
public class EnemyArmyUI_SetupHelper : MonoBehaviour
{
    [ContextMenu("Create Enemy Army Inspector UI")]
    void CreateEnemyArmyInspectorUI()
    {
        // Find or create canvas
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        // Create enemy army panel
        GameObject enemyPanel = CreateEnemyArmyPanel(canvas.transform);

        // Create and setup the inspector component
        GameObject inspectorObj = new GameObject("EnemyArmyInspector");
        EnemyArmyInspector inspector = inspectorObj.AddComponent<EnemyArmyInspector>();

        // Assign UI references
        inspector.enemyArmyPanel = enemyPanel;
        inspector.enemyArmyTitle = enemyPanel.transform.Find("Header/Title").GetComponent<TextMeshProUGUI>();
        inspector.enemyArmyInfoText = enemyPanel.transform.Find("Content/Scroll View/Viewport/Content/InfoText").GetComponent<TextMeshProUGUI>();
        inspector.closeButton = enemyPanel.transform.Find("Header/CloseButton").GetComponent<Button>();

        Debug.Log("Enemy Army Inspector UI created successfully!");
        Debug.Log("Usage: Hold LEFT CTRL + LEFT CLICK on enemy armies to inspect them");
    }

    GameObject CreateEnemyArmyPanel(Transform parent)
    {
        // Main panel
        GameObject panel = new GameObject("EnemyArmyPanel");
        panel.transform.SetParent(parent, false);

        RectTransform panelRect = panel.AddComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(400, 600);
        panelRect.anchorMin = new Vector2(0.7f, 0.1f);
        panelRect.anchorMax = new Vector2(0.95f, 0.9f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);

        // Add outline
        Outline outline = panel.AddComponent<Outline>();
        outline.effectColor = Color.red;
        outline.effectDistance = new Vector2(2, -2);

        // Header
        GameObject header = CreateHeader(panel.transform);

        // Content area
        GameObject content = CreateContentArea(panel.transform);

        // Initially hidden
        panel.SetActive(false);

        return panel;
    }

    GameObject CreateHeader(Transform parent)
    {
        GameObject header = new GameObject("Header");
        header.transform.SetParent(parent, false);

        RectTransform headerRect = header.AddComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0, 0.9f);
        headerRect.anchorMax = new Vector2(1, 1);
        headerRect.offsetMin = Vector2.zero;
        headerRect.offsetMax = Vector2.zero;

        Image headerImage = header.AddComponent<Image>();
        headerImage.color = new Color(0.8f, 0.2f, 0.2f, 1f);

        // Title
        GameObject title = new GameObject("Title");
        title.transform.SetParent(header.transform, false);

        RectTransform titleRect = title.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.05f, 0);
        titleRect.anchorMax = new Vector2(0.8f, 1);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;

        TextMeshProUGUI titleText = title.AddComponent<TextMeshProUGUI>();
        titleText.text = "Enemy Army";
        titleText.fontSize = 18;
        titleText.color = Color.white;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.MidlineLeft;

        // Close button
        GameObject closeButton = new GameObject("CloseButton");
        closeButton.transform.SetParent(header.transform, false);

        RectTransform closeRect = closeButton.AddComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(0.85f, 0.1f);
        closeRect.anchorMax = new Vector2(0.95f, 0.9f);
        closeRect.offsetMin = Vector2.zero;
        closeRect.offsetMax = Vector2.zero;

        Image closeImage = closeButton.AddComponent<Image>();
        closeImage.color = new Color(0.6f, 0.6f, 0.6f, 1f);

        Button closeBtn = closeButton.AddComponent<Button>();
        closeBtn.targetGraphic = closeImage;

        // Close button text
        GameObject closeText = new GameObject("Text");
        closeText.transform.SetParent(closeButton.transform, false);

        RectTransform closeTextRect = closeText.AddComponent<RectTransform>();
        closeTextRect.anchorMin = Vector2.zero;
        closeTextRect.anchorMax = Vector2.one;
        closeTextRect.offsetMin = Vector2.zero;
        closeTextRect.offsetMax = Vector2.zero;

        TextMeshProUGUI closeTextComponent = closeText.AddComponent<TextMeshProUGUI>();
        closeTextComponent.text = "×";
        closeTextComponent.fontSize = 16;
        closeTextComponent.color = Color.white;
        closeTextComponent.alignment = TextAlignmentOptions.Center;

        return header;
    }

    GameObject CreateContentArea(Transform parent)
    {
        GameObject content = new GameObject("Content");
        content.transform.SetParent(parent, false);

        RectTransform contentRect = content.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 0);
        contentRect.anchorMax = new Vector2(1, 0.9f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;

        // Scroll view
        GameObject scrollView = new GameObject("Scroll View");
        scrollView.transform.SetParent(content.transform, false);

        RectTransform scrollRect = scrollView.AddComponent<RectTransform>();
        scrollRect.anchorMin = Vector2.zero;
        scrollRect.anchorMax = Vector2.one;
        scrollRect.offsetMin = new Vector2(10, 10);
        scrollRect.offsetMax = new Vector2(-10, -10);

        ScrollRect scroll = scrollView.AddComponent<ScrollRect>();

        // Viewport
        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(scrollView.transform, false);

        RectTransform viewportRect = viewport.AddComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;

        Image viewportImage = viewport.AddComponent<Image>();
        viewportImage.color = new Color(0, 0, 0, 0);

        Mask mask = viewport.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        // Content
        GameObject scrollContent = new GameObject("Content");
        scrollContent.transform.SetParent(viewport.transform, false);

        RectTransform scrollContentRect = scrollContent.AddComponent<RectTransform>();
        scrollContentRect.anchorMin = new Vector2(0, 1);
        scrollContentRect.anchorMax = new Vector2(1, 1);
        scrollContentRect.pivot = new Vector2(0.5f, 1);
        scrollContentRect.sizeDelta = new Vector2(0, 1000);

        ContentSizeFitter fitter = scrollContent.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        VerticalLayoutGroup layout = scrollContent.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlHeight = false;
        layout.childControlWidth = false;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        // Info text
        GameObject infoText = new GameObject("InfoText");
        infoText.transform.SetParent(scrollContent.transform, false);

        RectTransform infoRect = infoText.AddComponent<RectTransform>();
        infoRect.anchorMin = Vector2.zero;
        infoRect.anchorMax = Vector2.one;

        TextMeshProUGUI infoTextComponent = infoText.AddComponent<TextMeshProUGUI>();
        infoTextComponent.text = "Click an enemy army to view information";
        infoTextComponent.fontSize = 12;
        infoTextComponent.color = Color.white;
        infoTextComponent.alignment = TextAlignmentOptions.TopLeft;
        infoTextComponent.textWrappingMode = TextWrappingModes.Normal;

        LayoutElement layoutElement = infoText.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = 800;
        layoutElement.flexibleHeight = 1;

        // Setup scroll view references
        scroll.content = scrollContentRect;
        scroll.viewport = viewportRect;
        scroll.horizontal = false;
        scroll.vertical = true;

        return content;
    }
}