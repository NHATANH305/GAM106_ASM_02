using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class GameUIController : MonoBehaviour
{
    [Header("Panels")]
    public GameObject panelLogin;
    public GameObject panelGame;

    [Header("Login")]
    public InputField inputUsername;
    public InputField inputPassword;
    public Button btnLogin;
    public Text txtLoginStatus;

    [Header("Game")]
    public Text txtWelcome;
    public Text txtBalance;
    public Dropdown dropdownClass;
    public InputField inputCharName;
    public Button btnCreate;
    public Dropdown dropdownCharacters;
    public Text txtStats;
    public Button btnLevelUp;
    public Text txtGameStatus;

    [Header("Đồng bộ")]
    [Tooltip("Chu kỳ hỏi lại API (giây) để bắt kịp thay đổi từ web.")]
    public float syncInterval = 3f;

    readonly List<CharacterClassDto> classes = new List<CharacterClassDto>();
    readonly List<CharacterDto> characters = new List<CharacterDto>();
    string token = "";
    bool busy; // đang gửi tạo/thăng cấp, tạm dừng polling để không đè dữ liệu

    void Start()
    {
        btnLogin.onClick.AddListener(OnLoginClicked);
        btnCreate.onClick.AddListener(OnCreateClicked);
        btnLevelUp.onClick.AddListener(OnLevelUpClicked);
        dropdownCharacters.onValueChanged.AddListener(OnCharacterSelected);

        ShowLogin();
        SetLoginStatus("Kết nối " + ApiClient.BaseUrl + " ...");
        StartCoroutine(ApiClient.GetClasses(
            list =>
            {
                classes.Clear();
                classes.AddRange(list);
                dropdownClass.ClearOptions();
                foreach (var c in classes)
                    dropdownClass.options.Add(new Dropdown.OptionData(
                        $"{c.name} (HP {c.baseHp} / ATK {c.baseAttack} / DEF {c.baseDefense})"));
                dropdownClass.RefreshShownValue();
                SetLoginStatus("Sẵn sàng đăng nhập.");
            },
            err => SetLoginStatus("Không tải được lớp nhân vật: " + err)));

        StartCoroutine(SyncLoop());
    }

    // Hỏi lại API theo chu kỳ: số dư Xu và nhân vật thay đổi từ web sẽ tự cập nhật.
    IEnumerator SyncLoop()
    {
        var wait = new WaitForSeconds(syncInterval);
        while (true)
        {
            yield return wait;
            if (token == "" || busy || !panelGame.activeSelf) continue;
            yield return SyncOnce();
        }
    }

    IEnumerator SyncOnce()
    {
        yield return ApiClient.GetMe(token,
            acc => UpdateAccount(acc.username, acc.role, acc.balance),
            _ => { /* polling im lặng, tránh nhấp nháy khi mạng chập chờn */ });

        yield return ApiClient.GetCharacters(token,
            ApplyCharacters,
            _ => { });
    }

    void ShowLogin()
    {
        panelLogin.SetActive(true);
        panelGame.SetActive(false);
    }

    void OnLoginClicked()
    {
        btnLogin.interactable = false;
        SetLoginStatus("Đang đăng nhập...");
        StartCoroutine(ApiClient.Login(inputUsername.text, inputPassword.text,
            res =>
            {
                token = res.token;
                SetLoginStatus("Đăng nhập thành công: " + res.username + " (" + res.role + ")");
                StartCoroutine(LoadAccountThenCharacters());
            },
            err =>
            {
                btnLogin.interactable = true;
                SetLoginStatus("Đăng nhập thất bại: " + err);
            }));
    }

    IEnumerator LoadAccountThenCharacters()
    {
        yield return ApiClient.GetMe(token,
            acc => UpdateAccount(acc.username, acc.role, acc.balance),
            err => txtBalance.text = "Không lấy được số dư: " + err);

        panelLogin.SetActive(false);
        panelGame.SetActive(true);
        btnLogin.interactable = true;
        yield return LoadCharacters();
    }

    void UpdateAccount(string username, string role, double balance)
    {
        txtWelcome.text = "Xin chào, " + username + " (" + role + ")";
        txtBalance.text = "Số dư: " + balance.ToString("N0") + " Xu";
    }

    IEnumerator LoadCharacters(string doneMessage = null)
    {
        SetGameStatus("Đang tải nhân vật...");
        yield return ApiClient.GetCharacters(token,
            list =>
            {
                ApplyCharacters(list);
                SetGameStatus(doneMessage ?? ("Đã tải " + characters.Count + " nhân vật."));
            },
            err => SetGameStatus("Tải nhân vật thất bại: " + err));
    }

    // Giữ nguyên nhân vật đang chọn khi danh sách được làm mới.
    void ApplyCharacters(List<CharacterDto> list)
    {
        int selectedId = (dropdownCharacters.value >= 0 && dropdownCharacters.value < characters.Count)
            ? characters[dropdownCharacters.value].id
            : -1;

        // Polling gọi hàm này mỗi vài giây: dữ liệu không đổi thì không dựng lại dropdown
        // (dựng lại sẽ đóng danh sách đang mở và làm nhấp nháy chữ).
        if (SameAsCurrent(list))
        {
            if (characters.Count > 0) OnCharacterSelected(dropdownCharacters.value);
            return;
        }

        characters.Clear();
        characters.AddRange(list);

        dropdownCharacters.ClearOptions();
        foreach (var c in characters)
            dropdownCharacters.options.Add(new Dropdown.OptionData(
                $"{c.name} - {c.className} - Lv {c.level}"));
        dropdownCharacters.RefreshShownValue();

        int index = selectedId < 0 ? 0 : characters.FindIndex(c => c.id == selectedId);
        if (index < 0) index = 0;

        if (characters.Count == 0)
        {
            txtStats.text = "Chưa có nhân vật. Hãy tạo nhân vật mới.";
            btnLevelUp.interactable = false;
            return;
        }

        dropdownCharacters.SetValueWithoutNotify(index);
        btnLevelUp.interactable = !busy;
        OnCharacterSelected(index);
    }

    bool SameAsCurrent(List<CharacterDto> list)
    {
        if (list.Count != characters.Count) return false;
        for (int i = 0; i < list.Count; i++)
        {
            var a = characters[i];
            var b = list[i];
            if (a.id != b.id || a.level != b.level || a.hp != b.hp ||
                a.attack != b.attack || a.defense != b.defense ||
                a.name != b.name || a.className != b.className) return false;
        }
        return true;
    }

    void OnCharacterSelected(int index)
    {
        if (index < 0 || index >= characters.Count) return;
        var c = characters[index];
        txtStats.text =
            $"Tên: {c.name}\nLớp: {c.className}\nCấp: {c.level}\nHP: {c.hp}\nTấn công: {c.attack}\nPhòng thủ: {c.defense}";
    }

    void OnCreateClicked()
    {
        if (classes.Count == 0)
        {
            SetGameStatus("Chưa tải được danh sách lớp nhân vật.");
            return;
        }
        var name = inputCharName.text.Trim();
        if (name.Length < 2 || name.Length > 50)
        {
            SetGameStatus("Tên nhân vật phải từ 2 đến 50 ký tự.");
            return;
        }

        int classId = classes[dropdownClass.value].id;
        busy = true;
        btnCreate.interactable = false;
        SetGameStatus("Đang tạo nhân vật...");
        StartCoroutine(ApiClient.CreateCharacter(token, name, classId,
            created =>
            {
                busy = false;
                btnCreate.interactable = true;
                inputCharName.text = "";
                StartCoroutine(LoadCharacters("Đã tạo nhân vật " + created.name + " (" + created.className + ")."));
            },
            err =>
            {
                busy = false;
                btnCreate.interactable = true;
                SetGameStatus("Tạo nhân vật thất bại: " + err);
            }));
    }

    void OnLevelUpClicked()
    {
        int index = dropdownCharacters.value;
        if (index < 0 || index >= characters.Count) return;

        busy = true;
        btnLevelUp.interactable = false;
        SetGameStatus("Đang thăng cấp...");
        StartCoroutine(ApiClient.LevelUp(token, characters[index].id,
            updated =>
            {
                busy = false;
                StartCoroutine(LoadCharacters(
                    $"{updated.name} đã lên cấp {updated.level}! HP {updated.hp} / ATK {updated.attack} / DEF {updated.defense}"));
            },
            err =>
            {
                busy = false;
                btnLevelUp.interactable = true;
                SetGameStatus("Thăng cấp thất bại: " + err);
            }));
    }

    void SetLoginStatus(string msg) => txtLoginStatus.text = msg;
    void SetGameStatus(string msg) => txtGameStatus.text = msg;
}
