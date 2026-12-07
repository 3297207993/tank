using System.Net;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class ClientViewManager : MonoBehaviour
{
    // Start is called before the first frame update
    TextField addressInputField;
    TextField portInputField;
    TextField nameInputField;
    Button okButton;
    Button quitButton;
    Label tipLabel;
    Label portPlaceholder;

    UnityTransport transport;
    ushort defaultPort = 7777;
    bool connecting;
    bool destroyed;
    RoomBrowser roomBrowser;

    void Start()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        addressInputField = root.Q<TextField>("address");
        portInputField = root.Q<TextField>("port");
        nameInputField = root.Q<TextField>("name");
        okButton = root.Q<Button>("ok");
        quitButton = root.Q<Button>("quit");
        tipLabel = root.Q<Label>("tip");
        portPlaceholder = root.Q<Label>("portPlaceholder");
        ApplyLanguage(root);

        transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        // 端口留空时用场景里给 UnityTransport 配的默认端口
        defaultPort = transport.ConnectionData.Port;
        if (defaultPort == 0) defaultPort = 7777;
        // 2022.3 的 TextField 还没有 placeholder 接口，这里用叠一层的 Label 当占位符
        portPlaceholder.text = defaultPort.ToString();

        okButton.clicked += Connect;
        quitButton.clicked += () =>
        {
            NetworkManager.Singleton.Shutdown();
            Destroy(NetworkManager.Singleton.gameObject);
            SceneManager.LoadScene("start");
        };
        nameInputField.RegisterValueChangedCallback((evt) =>
        {
            clientName = evt.newValue;
            RefreshInputState();
        });
        addressInputField.RegisterValueChangedCallback((evt) =>
        {
            // 地址里自带端口（如 http://example.com:7788）时同步到端口栏，让玩家看到实际用的端口
            if (ServerAddress.TryParse(evt.newValue, out _, out var urlPort, out _) && urlPort.HasValue)
            {
                portInputField.SetValueWithoutNotify(urlPort.Value.ToString());
            }
            RefreshInputState();
        });
        portInputField.RegisterValueChangedCallback((evt) =>
        {
            RefreshInputState();
        });
        RefreshInputState();

        // 房间发现失败也不影响手动填写地址，所以不在这里阻断流程
        roomBrowser = gameObject.AddComponent<RoomBrowser>();
        roomBrowser.RoomSelected += OnRoomSelected;
    }

    // 语言只能在开始菜单切换，这里进入场景时按当前语言铺一次静态文案
    static void ApplyLanguage(VisualElement root)
    {
        root.EnableInClassList("lang-en", Localization.Current == GameLanguage.English);
        root.SetLocalizedText("title", "join.title");
        root.SetLocalizedText("subtitle", "join.subtitle");
        root.SetLocalizedText("discoverTitle", "join.nearbyRooms");
        root.SetLocalizedText("refresh", "join.refresh");
        root.SetLocalizedText("discoverHint", "join.searching");
        root.SetLocalizedText("nameLabel", "join.name");
        root.SetLocalizedText("addressLabel", "join.address");
        root.SetLocalizedText("portLabel", "join.port");
        root.SetLocalizedText("ok", "join.confirm");
        root.SetLocalizedText("quit", "join.quit");
    }

    void OnRoomSelected(DiscoveredRoom room)
    {
        if (room == null) return;

        addressInputField.SetValueWithoutNotify(room.Address);
        portInputField.SetValueWithoutNotify(room.Info.gamePort != 0 ? room.Info.gamePort.ToString() : string.Empty);
        RefreshInputState();
        SetTip(Localization.Format("join.selected", room.Info.roomName, room.Address, room.Info.gamePort));
    }

    void RefreshInputState()
    {
        var nameEmpty = string.IsNullOrWhiteSpace(nameInputField.value);
        var addressEmpty = string.IsNullOrWhiteSpace(addressInputField.value);
        var portEmpty = string.IsNullOrWhiteSpace(portInputField.value);
        var addressOk = ServerAddress.TryParse(addressInputField.value, out _, out _, out var addressError);
        var portOk = ServerAddress.TryParsePort(portInputField.value, out _, out var portError);

        SetFieldState(addressInputField, addressEmpty, addressOk);
        SetFieldState(portInputField, portEmpty, portOk);
        portPlaceholder.style.display = portEmpty ? DisplayStyle.Flex : DisplayStyle.None;

        // 名字必填：空着会沿用静态字段的默认值“房主”，和大厅里的房主重名
        if (!addressEmpty && !addressOk) SetTip(addressError, true);
        else if (!portEmpty && !portOk) SetTip(portError, true);
        else if (nameEmpty) SetTip(Localization.Get("join.nameRequired"));
        else SetTip(string.Empty);

        okButton.SetEnabled(!nameEmpty && addressOk && portOk && !connecting);
    }

    static void SetFieldState(TextField field, bool empty, bool valid)
    {
        // 没填或填对了就用样式表里的默认描边，填错了整个框变红
        if (empty || valid)
        {
            field.style.borderTopColor = StyleKeyword.Null;
            field.style.borderRightColor = StyleKeyword.Null;
            field.style.borderBottomColor = StyleKeyword.Null;
            field.style.borderLeftColor = StyleKeyword.Null;
        }
        else
        {
            field.style.borderTopColor = ErrorColor;
            field.style.borderRightColor = ErrorColor;
            field.style.borderBottomColor = ErrorColor;
            field.style.borderLeftColor = ErrorColor;
        }
    }

    void SetTip(string text, bool isError = false)
    {
        tipLabel.text = text;
        tipLabel.EnableInClassList("tip--error", isError);
    }

    static readonly Color ErrorColor = new Color(0.93f, 0.41f, 0.35f);

    async void Connect()
    {
        if (connecting) return;

        var name = (nameInputField.value ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            // 按钮本来就会禁用，这里再兜一层，防止以后接了回车键之类的入口绕过校验
            RefreshInputState();
            SetTip(Localization.Get("join.nameRequired"), true);
            return;
        }

        if (!ServerAddress.TryParse(addressInputField.value, out var host, out var addressPort, out var error))
        {
            RefreshInputState();
            SetTip(error, true);
            return;
        }
        if (!ServerAddress.TryParsePort(portInputField.value, out var fieldPort, out error))
        {
            RefreshInputState();
            SetTip(error, true);
            return;
        }

        // 端口栏 > 地址里写的端口 > 默认端口
        var port = fieldPort ?? addressPort ?? defaultPort;

        connecting = true;
        RefreshInputState();
        SetTip(Localization.Get("join.resolving"));

        try
        {
            var address = host;
            if (!IPAddress.TryParse(host, out _))
            {
                var resolved = await ResolveHostAsync(host);
                if (destroyed) return;
                if (resolved == null)
                {
                    connecting = false;
                    RefreshInputState();
                    SetTip(Localization.Format("join.resolveFailed", host), true);
                    return;
                }
                address = resolved;
            }

            if (NetworkManager.Singleton == null) return;

            // 去掉首尾空白后再交给服务器，大厅里不会出现“ 张三 ”这种名字
            clientName = name;
            transport.ConnectionData.Address = address;
            transport.ConnectionData.Port = port;

            if (NetworkManager.Singleton.StartClient()) SetTip(Localization.Format("join.connecting", host, port));
            else
            {
                connecting = false;
                RefreshInputState();
                SetTip(Localization.Get("join.connectFailed"), true);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            if (destroyed) return;
            connecting = false;
            RefreshInputState();
            SetTip(Localization.Get("join.connectFailed"), true);
        }
    }

    // 放到后台线程查 DNS，避免域名解析卡住界面
    static Task<string> ResolveHostAsync(string host)
    {
        return Task.Run(() => ServerAddress.Resolve(host));
    }

    void OnDestroy()
    {
        destroyed = true;
        if (roomBrowser != null) roomBrowser.RoomSelected -= OnRoomSelected;
    }

    static string clientNameValue;

    /// <summary>大厅里显示的玩家名；没填时用当前语言下的“房主 / Host”。</summary>
    public static string clientName
    {
        get => string.IsNullOrEmpty(clientNameValue)
            ? Localization.Get("player.defaultHostName")
            : clientNameValue;
        set => clientNameValue = value;
    }
}
