using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 主界面控制器：开始游戏 / 选择难度 / 退出游戏 / 图鉴（禁用）<br/>
/// <br/>
/// 场景 <c>Assets/Scenes/MainMenu.unity</c> 上挂着本脚本，按钮通过 Inspector 拖进来
/// （或用 <see cref="AutoBind"/> 按固定名字自动找，场景重做也不会漏绑定）。<br/>
/// <br/>
/// ⚠ 难度目前<b>只记录玩家选了哪个</b>，对局数值没有任何差异，
/// 详见 <see cref="DifficultySettings"/>。
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("=== 场景切换 ===")]
    [Tooltip("点「开始游戏」加载的场景名，留空则用 GameSettings.GameSceneName")]
    public string gameSceneName = "";

    [Header("=== 主按钮 ===")]
    public Button StartButton;
    public Button QuitButton;

    [Header("=== 难度选择 ===")]
    [Tooltip("5 个难度按钮，顺序必须是：宝宝 / 简单 / 普通 / 困难 / 噩梦")]
    public List<Button> DifficultyButtons = new();

    [Tooltip("难度说明文字（可留空，留空则不显示说明）")]
    public Text DifficultyTipText;

    [Tooltip("难度按钮的普通底色")]
    public Color DifficultyNormalColor = new(0.85f, 0.85f, 0.85f, 1f);

    [Tooltip("难度按钮被选中时的底色（高亮）")]
    public Color DifficultySelectedColor = new(1f, 0.78f, 0.15f, 1f);

    [Header("=== 图鉴 ===")]
    public Button CodexButton;

    /// <summary>图鉴界面（可留空，会在运行时自动创建并挂到画布上）</summary>
    public CodexUI Codex;

    [Header("=== 新手教程 ===")]
    [Tooltip("图鉴正下方那个按钮。留空会在运行时自动创建（外观跟着图鉴按钮走）")]
    public Button TutorialButton;

    /// <summary>教程界面（可留空，会在运行时自动创建并挂到画布上）</summary>
    public TutorialUI Tutorial;

    [Header("=== 流派选择 ===")]
    [Tooltip("点「开始游戏」时弹出的本局流派选择面板。留空会在运行时自动创建")]
    public TribeSelectionUI TribeSelection;

    [Header("=== 对局报告 ===")]
    [Tooltip("右下角那个小按钮，点了打开报告文件夹。留空会在运行时自动创建")]
    public Button ReportButton;

    private void Start()
    {
        if (DifficultyButtons == null || DifficultyButtons.Count == 0) AutoBind();

        //开始游戏
        if (StartButton != null)
        {
            StartButton.onClick.RemoveListener(StartGame);
            StartButton.onClick.AddListener(StartGame);
        }

        //退出游戏
        if (QuitButton != null)
        {
            QuitButton.onClick.RemoveListener(QuitGame);
            QuitButton.onClick.AddListener(QuitGame);
        }

        //难度按钮：按顺序绑定
        for (int i = 0; i < DifficultyButtons.Count; i++)
        {
            Button button = DifficultyButtons[i];
            if (button == null) continue;
            if (i >= GameSettings.AllDifficulties.Length) break;

            Difficulty difficulty = GameSettings.AllDifficulties[i];
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(delegate { SelectDifficulty(difficulty); });
        }

        //图鉴：点开弹出图鉴面板
        SetupCodex();

        //新手教程：图鉴正下方的按钮
        SetupTutorial();

        //本局流派选择器（点「开始游戏」时弹出）
        SetupTribeSelection();

        //右下角「对局报告」小按钮
        SetupReportButton();

        //按存档里记住的难度刷新高亮
        RefreshDifficultyHighlight();
    }

    /// <summary>
    /// 场景里没手动绑定难度按钮时，按固定名字自动找（Difficulty_0 ~ Difficulty_4）
    /// </summary>
    private void AutoBind()
    {
        DifficultyButtons = new List<Button>();

        for (int i = 0; i < GameSettings.AllDifficulties.Length; i++)
        {
            GameObject go = GameObject.Find($"Difficulty_{i}");
            DifficultyButtons.Add(go != null ? go.GetComponent<Button>() : null);
        }
    }

    /// <summary>
    /// 选择难度：只记住选择并刷新高亮，对本局数值没有任何影响
    /// </summary>
    public void SelectDifficulty(Difficulty difficulty)
    {
        GameSettings.Current = difficulty;
        RefreshDifficultyHighlight();
    }

    /// <summary>
    /// 刷新 5 个难度按钮的高亮状态
    /// </summary>
    private void RefreshDifficultyHighlight()
    {
        Difficulty current = GameSettings.Current;

        for (int i = 0; i < DifficultyButtons.Count; i++)
        {
            Button button = DifficultyButtons[i];
            if (button == null) continue;

            bool selected = i < GameSettings.AllDifficulties.Length
                            && GameSettings.AllDifficulties[i] == current;

            Image image = button.GetComponent<Image>();
            if (image != null) image.color = selected ? DifficultySelectedColor : DifficultyNormalColor;

            //选中的加粗一点，不只靠颜色区分（色弱也看得出来）
            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        if (DifficultyTipText != null)
        {
            DifficultyTipText.text = BuildDifficultyTip(current);
        }
    }

    /// <summary>
    /// 难度说明文案<br/>
    /// 描述文字写在 <see cref="DifficultySettings.description"/>，这里只负责拼接
    /// </summary>
    private static string BuildDifficultyTip(Difficulty difficulty)
    {
        return $"{GameSettings.DifficultyLabel(difficulty)}：{GameSettings.Get(difficulty).description}";
    }

    /// <summary>
    /// 开始游戏：先弹流派选择，确认后才进入对局场景
    /// </summary>
    public void StartGame()
    {
        if (TribeSelection == null)
        {
            //没搭出来（极端情况）就直接进对局，不让玩家卡在主界面
            Debug.LogWarning("[流派] 选择器不存在，直接开始游戏");
            LoadGameScene();
            return;
        }

        TribeSelection.Open(LoadGameScene);
    }

    /// <summary>真正加载对局场景</summary>
    private void LoadGameScene()
    {
        string scene = string.IsNullOrEmpty(gameSceneName)
            ? GameSettings.GameSceneName
            : gameSceneName;

        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }

    /// <summary>
    /// 退出游戏（编辑器里退出播放模式）
    /// </summary>
    public void QuitGame()
    {
        //编辑器里 Application.Quit() 没反应，改成退出播放模式，方便调试
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>
    /// 搭建图鉴：确保 CodexUI 存在并挂到主界面画布上，再把图鉴按钮接上
    /// </summary>
    private void SetupCodex()
    {
        if (Codex == null) Codex = FindObjectOfType<CodexUI>(includeInactive: true);

        //画布根：优先用图鉴按钮所在的画布，其次找场景里的任意 Canvas
        RectTransform canvasRoot = null;

        if (CodexButton != null)
        {
            Canvas c = CodexButton.GetComponentInParent<Canvas>();
            if (c != null) canvasRoot = c.transform as RectTransform;
        }

        if (canvasRoot == null)
        {
            Canvas any = FindObjectOfType<Canvas>();
            if (any != null) canvasRoot = any.transform as RectTransform;
        }

        if (canvasRoot == null)
        {
            Debug.LogWarning("[图鉴] 场景里找不到 Canvas，图鉴无法创建");
            return;
        }

        if (Codex == null)
        {
            GameObject go = new GameObject("CodexUI");
            go.transform.SetParent(transform, false);
            Codex = go.AddComponent<CodexUI>();
        }

        Codex.EnsureBuilt(canvasRoot);

        if (CodexButton != null)
        {
            CodexButton.interactable = true;
            CodexButton.onClick.RemoveListener(CodexButtonOnClick);
            CodexButton.onClick.AddListener(CodexButtonOnClick);
        }
    }

    /// <summary>
    /// 图鉴按钮被点：打开图鉴面板
    /// </summary>
    public void CodexButtonOnClick()
    {
        Codex?.Open();
    }

    // ==================================================================
    // 新手教程
    // ==================================================================

    /// <summary>
    /// 搭建新手教程：确保 <see cref="TutorialUI"/> 存在，并在图鉴按钮正下方补一个同款按钮
    /// </summary>
    private void SetupTutorial()
    {
        RectTransform canvasRoot = FindCanvasRoot();
        if (canvasRoot == null)
        {
            Debug.LogWarning("[教程] 场景里找不到 Canvas，教程无法创建");
            return;
        }

        if (Tutorial == null) Tutorial = FindObjectOfType<TutorialUI>(includeInactive: true);

        if (Tutorial == null)
        {
            GameObject go = new GameObject("TutorialUI");
            go.transform.SetParent(transform, false);
            Tutorial = go.AddComponent<TutorialUI>();
        }

        Tutorial.EnsureBuilt(canvasRoot);

        if (TutorialButton == null) TutorialButton = CreateTutorialButton(canvasRoot);
        if (TutorialButton == null) return;

        TutorialButton.onClick.RemoveListener(TutorialButtonOnClick);
        TutorialButton.onClick.AddListener(TutorialButtonOnClick);
    }

    /// <summary>点「教程」：打开教程面板</summary>
    public void TutorialButtonOnClick()
    {
        Tutorial?.Open();
    }

    // ==================================================================
    // 流派选择
    // ==================================================================

    /// <summary>
    /// 搭建流派选择器：确保 <see cref="TribeSelectionUI"/> 存在并挂到主界面画布上
    /// </summary>
    private void SetupTribeSelection()
    {
        RectTransform canvasRoot = FindCanvasRoot();
        if (canvasRoot == null)
        {
            Debug.LogWarning("[流派] 场景里找不到 Canvas，选择器无法创建");
            return;
        }

        if (TribeSelection == null) TribeSelection = FindObjectOfType<TribeSelectionUI>(includeInactive: true);

        if (TribeSelection == null)
        {
            GameObject go = new GameObject("TribeSelectionUI");
            go.transform.SetParent(transform, false);
            TribeSelection = go.AddComponent<TribeSelectionUI>();
        }

        TribeSelection.EnsureBuilt(canvasRoot);
    }

    /// <summary>
    /// 运行时创建「教程」按钮：<b>外观完全照搬图鉴按钮</b>（同一张 sprite / 同色 / 同字号），
    /// 只把位置往下挪一格。这样以后调图鉴按钮的样式，这里会自动跟上。
    /// </summary>
    private Button CreateTutorialButton(RectTransform canvasRoot)
    {
        GameObject go = new GameObject("TutorialButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(canvasRoot, false);

        RectTransform rt = (RectTransform)go.transform;
        Image img = go.GetComponent<Image>();

        //默认值（场景里没有图鉴按钮时用，和图鉴按钮的原始值保持一致）
        Vector2 pivot = new Vector2(0f, 1f);
        Vector2 size = new Vector2(130f, 130f);
        Vector2 pos = new Vector2(20f, -160f);
        int labelSize = 44;
        Color labelColor = new Color(0.196f, 0.196f, 0.196f, 1f);

        //有图鉴按钮就照着它摆：同一列、正下方
        if (CodexButton != null)
        {
            RectTransform codexRt = CodexButton.transform as RectTransform;
            if (codexRt != null)
            {
                rt.anchorMin = codexRt.anchorMin;
                rt.anchorMax = codexRt.anchorMax;

                pivot = codexRt.pivot;
                size = codexRt.sizeDelta;

                //往下挪「一个按钮高 + 10px 间距」
                pos = codexRt.anchoredPosition + new Vector2(0f, -codexRt.sizeDelta.y - 10f);
            }

            Image codexImg = CodexButton.GetComponent<Image>();
            if (codexImg != null)
            {
                img.sprite = codexImg.sprite;
                img.type = codexImg.type;
                img.color = codexImg.color;
            }

            //按钮文字的字号/颜色也跟着图鉴按钮走
            Text codexLabel = CodexButton.GetComponentInChildren<Text>(true);
            if (codexLabel != null)
            {
                labelSize = codexLabel.fontSize;
                labelColor = codexLabel.color;
            }
        }
        else
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            img.color = new Color(0.62f, 0.62f, 0.66f, 1f);
        }

        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        Button button = go.GetComponent<Button>();
        button.targetGraphic = img;

        //按钮文字
        GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(go.transform, false);

        RectTransform textRt = (RectTransform)textGo.transform;
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        Text label = textGo.GetComponent<Text>();
        label.text = "教程";
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = labelSize;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = labelColor;
        label.raycastTarget = false;

        return button;
    }

    // ==================================================================
    // 对局报告
    // ==================================================================

    /// <summary>
    /// 搭建右下角的「对局报告」按钮<br/>
    /// 故意做得很不起眼（小字号 / 半透明），不抢主界面视线
    /// </summary>
    private void SetupReportButton()
    {
        if (ReportButton == null)
        {
            RectTransform canvasRoot = FindCanvasRoot();
            if (canvasRoot == null) return;

            ReportButton = CreateReportButton(canvasRoot);
        }

        if (ReportButton == null) return;

        ReportButton.onClick.RemoveListener(ReportButtonOnClick);
        ReportButton.onClick.AddListener(ReportButtonOnClick);
    }

    /// <summary>点「对局报告」：打开报告文件夹</summary>
    public void ReportButtonOnClick()
    {
        GameReportWriter.OpenFolder();
    }

    /// <summary>找主界面的画布根（优先图鉴按钮所在的画布）</summary>
    private RectTransform FindCanvasRoot()
    {
        if (CodexButton != null)
        {
            Canvas c = CodexButton.GetComponentInParent<Canvas>();
            if (c != null) return c.transform as RectTransform;
        }

        if (ReportButton != null)
        {
            Canvas c = ReportButton.GetComponentInParent<Canvas>();
            if (c != null) return c.transform as RectTransform;
        }

        Canvas any = FindObjectOfType<Canvas>();
        return any != null ? any.transform as RectTransform : null;
    }

    /// <summary>
    /// 运行时创建一个右下角的小按钮（不用改场景，重做界面也不会丢）<br/>
    /// 尺寸/颜色都刻意做小做淡
    /// </summary>
    private static Button CreateReportButton(RectTransform canvasRoot)
    {
        GameObject go = new GameObject("ReportButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(canvasRoot, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-14f, 14f);
        rt.sizeDelta = new Vector2(120f, 28f);

        Image bg = go.GetComponent<Image>();
        bg.color = new Color(0.12f, 0.12f, 0.12f, 0.45f);

        Button button = go.GetComponent<Button>();
        button.targetGraphic = bg;

        GameObject textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(go.transform, false);

        RectTransform textRt = (RectTransform)textGo.transform;
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        Text label = textGo.GetComponent<Text>();
        label.text = "对局报告";
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = 13;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(0.88f, 0.88f, 0.88f, 0.85f);
        label.raycastTarget = false;

        return button;
    }
}
