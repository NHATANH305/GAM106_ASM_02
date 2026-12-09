using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

// Tạo Scene GameUI cho ASM 2: Canvas 1920x1080, PanelLogin, PanelGame.
// Chạy: Tools > Game UI > Build Scene
// Bố cục: mọi phần tử nằm trong Card của nó, xếp dọc bằng con trỏ y để không chồng lấn.
public static class BuildGameUIScene
{
    const string ScenePath = "Assets/Scenes/GameUI.unity";

    static readonly Color BgColor = new Color32(10, 15, 28, 255);
    static readonly Color CardColor = new Color32(19, 27, 46, 255);
    static readonly Color AccentColor = new Color32(37, 99, 235, 255);
    static readonly Color TextColor = new Color32(226, 232, 240, 255);
    static readonly Color MutedColor = new Color32(148, 163, 184, 255);
    static readonly Color FieldColor = new Color32(248, 250, 252, 255);
    static readonly Color FieldTextColor = new Color32(15, 23, 42, 255);
    static readonly Color PlaceholderColor = new Color32(100, 116, 139, 255);
    static readonly Color GoldColor = new Color32(250, 204, 21, 255);

    [MenuItem("Tools/Game UI/Build Scene")]
    public static void Build()
    {
        EditorSceneManager.SaveOpenScenes();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera", typeof(Camera));
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = BgColor;
        cam.orthographic = true;
        camGo.tag = "MainCamera";

        // activeInputHandler = Input System Package
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var panelLogin = Panel(canvasGo.transform, "PanelLogin");
        BuildLoginPanel(panelLogin.transform, out var inputUsername, out var inputPassword,
            out var btnLogin, out var txtLoginStatus);

        var panelGame = Panel(canvasGo.transform, "PanelGame");
        BuildGamePanel(panelGame.transform,
            out var txtWelcome, out var txtBalance, out var dropdownClass, out var inputCharName,
            out var btnCreate, out var dropdownCharacters, out var txtStats,
            out var btnLevelUp, out var txtGameStatus);

        var ctrl = canvasGo.AddComponent<GameUIController>();
        ctrl.panelLogin = panelLogin;
        ctrl.panelGame = panelGame;
        ctrl.inputUsername = inputUsername;
        ctrl.inputPassword = inputPassword;
        ctrl.btnLogin = btnLogin;
        ctrl.txtLoginStatus = txtLoginStatus;
        ctrl.txtWelcome = txtWelcome;
        ctrl.txtBalance = txtBalance;
        ctrl.dropdownClass = dropdownClass;
        ctrl.inputCharName = inputCharName;
        ctrl.btnCreate = btnCreate;
        ctrl.dropdownCharacters = dropdownCharacters;
        ctrl.txtStats = txtStats;
        ctrl.btnLevelUp = btnLevelUp;
        ctrl.txtGameStatus = txtGameStatus;

        // Chỉ bật PanelLogin khi mở scene, tránh 2 panel chồng nhau trong Scene View.
        panelGame.SetActive(false);

        System.IO.Directory.CreateDirectory(Application.dataPath + "/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("Đã tạo scene " + ScenePath);
    }

    static void BuildLoginPanel(Transform root, out InputField inputUsername, out InputField inputPassword,
        out Button btnLogin, out Text txtLoginStatus)
    {
        Label(root, "Title", "GAM106 - ASM 2", 0, 300, 1200, 72, 54, TextColor, TextAnchor.MiddleCenter);
        Label(root, "Subtitle", "Đăng nhập bằng tài khoản web để đồng bộ số dư Xu",
            0, 238, 1200, 38, 22, MutedColor, TextAnchor.MiddleCenter);

        var card = Card(root, 0, -40, 720, 520);

        float y = 200f;
        Label(card, "LabelUsername", "Tài khoản", 0, y, 620, 32, 22, MutedColor);
        inputUsername = Input(card, "InputUsername", 0, y - 60, 620, 58, "player01", 24);

        y -= 140;
        Label(card, "LabelPassword", "Mật khẩu", 0, y, 620, 32, 22, MutedColor);
        inputPassword = Input(card, "InputPassword", 0, y - 60, 620, 58, "Password123!", 24);
        inputPassword.contentType = InputField.ContentType.Password;

        btnLogin = Button(card, "ButtonLogin", "ĐĂNG NHẬP", 0, -155, 620, 68, 26);

        txtLoginStatus = Label(root, "TextLoginStatus", "Đang khởi động...", 0, -360, 1200, 80, 22,
            MutedColor, TextAnchor.MiddleCenter);
    }

    static void BuildGamePanel(Transform root,
        out Text txtWelcome, out Text txtBalance, out Dropdown dropdownClass, out InputField inputCharName,
        out Button btnCreate, out Dropdown dropdownCharacters, out Text txtStats,
        out Button btnLevelUp, out Text txtGameStatus)
    {
        // Thanh đầu trang
        txtWelcome = Label(root, "TextWelcome", "Xin chào", -480, 468, 900, 54, 34, TextColor, TextAnchor.MiddleLeft);
        txtBalance = Label(root, "TextBalance", "Số dư: 0 Xu", -480, 410, 700, 44, 26, GoldColor, TextAnchor.MiddleLeft);

        // Cột trái: tạo nhân vật
        var left = Card(root, -470, -70, 820, 640);
        float y = 262f;
        Label(left, "LabelClass", "Lớp nhân vật", 0, y, 720, 34, 22, MutedColor);
        dropdownClass = Dropdown(left, "DropdownClass", 0, y - 52, 720, 58, 22);

        y -= 122;
        Label(left, "LabelName", "Tên nhân vật", 0, y, 720, 34, 22, MutedColor);
        inputCharName = Input(left, "InputCharName", 0, y - 52, 720, 58, "Nhập tên nhân vật...", 24);

        btnCreate = Button(left, "ButtonCreate", "TẠO NHÂN VẬT", 0, -40, 720, 68, 24);

        txtGameStatus = Label(left, "TextGameStatus", "", 0, -190, 720, 160, 20, MutedColor);

        // Cột phải: nhân vật đang có
        var right = Card(root, 470, -70, 820, 640);
        Label(right, "LabelCharacters", "Nhân vật của bạn", 0, 262, 720, 34, 22, MutedColor);
        dropdownCharacters = Dropdown(right, "DropdownCharacters", 0, 210, 720, 58, 22);

        txtStats = Label(right, "TextStats", "Chưa có nhân vật.", 0, 65, 720, 210, 24, TextColor);

        btnLevelUp = Button(right, "ButtonLevelUp", "THĂNG CẤP", 0, -165, 720, 68, 26);
    }

    // ---------- helpers ----------

    static Font DefaultFont()
    {
        var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return f != null ? f : Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    static GameObject Panel(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = BgColor;
        return go;
    }

    static RectTransform At(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.one * 0.5f;
        rt.anchorMax = Vector2.one * 0.5f;
        rt.pivot = Vector2.one * 0.5f;
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    static RectTransform Card(Transform parent, float x, float y, float w, float h)
    {
        var rt = At(parent, "Card", x, y, w, h);
        rt.gameObject.AddComponent<Image>().color = CardColor;
        return rt;
    }

    static Text Label(Transform parent, string name, string content, float x, float y, float w, float h,
        int fontSize, Color color, TextAnchor anchor = TextAnchor.UpperLeft)
    {
        var rt = At(parent, name, x, y, w, h);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = DefaultFont();
        t.text = content;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = 1.15f;
        return t;
    }

    static InputField Input(Transform parent, string name, float x, float y, float w, float h,
        string placeholder, int fontSize)
    {
        var go = DefaultControls.CreateInputField(new DefaultControls.Resources());
        Fit(go, parent, x, y, w, h);

        var field = go.GetComponent<InputField>();
        go.GetComponent<Image>().color = FieldColor;
        field.textComponent.font = DefaultFont();
        field.textComponent.fontSize = fontSize;
        field.textComponent.color = FieldTextColor;
        if (field.placeholder is Text ph)
        {
            ph.font = DefaultFont();
            ph.fontSize = fontSize;
            ph.color = PlaceholderColor;
            ph.text = placeholder;
        }
        return field;
    }

    static Button Button(Transform parent, string name, string label, float x, float y, float w, float h,
        int fontSize)
    {
        var go = DefaultControls.CreateButton(new DefaultControls.Resources());
        Fit(go, parent, x, y, w, h);

        var img = go.GetComponent<Image>();
        img.color = AccentColor;

        var button = go.GetComponent<Button>();
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.88f, 0.92f, 1f, 1f);
        colors.pressedColor = new Color(0.75f, 0.83f, 1f, 1f);
        button.colors = colors;

        var text = go.GetComponentInChildren<Text>();
        text.font = DefaultFont();
        text.text = label;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.color = Color.white;
        return button;
    }

    static Dropdown Dropdown(Transform parent, string name, float x, float y, float w, float h, int fontSize)
    {
        var go = DefaultControls.CreateDropdown(new DefaultControls.Resources());
        Fit(go, parent, x, y, w, h);

        var dropdown = go.GetComponent<Dropdown>();
        go.GetComponent<Image>().color = FieldColor;
        foreach (var t in go.GetComponentsInChildren<Text>(true))
        {
            t.font = DefaultFont();
            t.fontSize = fontSize;
            t.color = FieldTextColor;
        }
        dropdown.captionText.color = FieldTextColor;
        return dropdown;
    }

    static void Fit(GameObject go, Transform parent, float x, float y, float w, float h)
    {
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = Vector2.one * 0.5f;
        rt.pivot = Vector2.one * 0.5f;
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }
}
