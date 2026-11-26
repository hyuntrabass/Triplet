using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

public class NetworkSessionController : MonoBehaviour
{
    public const int MaxPlayers = 3;

    [SerializeField]
    private NetworkManager _networkManager;

    private ISession _session;

    public bool IsBusy { get; private set; }

    public bool HasSession => _session != null;

    public bool CanConnect =>
        !IsBusy &&
        !HasSession &&
        !_networkManager.IsListening;

    public bool IsHost => _networkManager.IsHost;

    public bool IsConnected =>
        _networkManager.IsHost ||
        _networkManager.IsConnectedClient;

    public string RoomCode => _session?.Code ?? string.Empty;

    public int PlayerCount => _session?.PlayerCount ?? 0;

    public string Status { get; private set; } =
        "방을 만들거나 참가 코드를 입력하세요.";

    public event Action StateChanged;

    private void HandleSessionChanged()
    {
        StateChanged?.Invoke();
    }

    private void HandleConnectionEvent(
        NetworkManager manager,
        ConnectionEventData data)
    {
        Debug.Log(
            $"네트워크: {data.EventType}, ClientId: {data.ClientId}");

        if (manager.IsServer)
        {
            Debug.Log(
                $"실제 연결 인원: {manager.ConnectedClientsIds.Count}");
        }

        StateChanged?.Invoke();
    }

    private async Task InitializeServicesAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            var options = new InitializationOptions();

#if UNITY_EDITOR
            // 같은 PC에서 실행하는 Editor마다 다른 계정으로 테스트합니다.
            using var process =
                System.Diagnostics.Process.GetCurrentProcess();

            options.SetProfile($"editor_{process.Id}");
#endif

            await UnityServices.InitializeAsync(options);
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    private async Task ConnectAsync(
        Func<Task<ISession>> connect,
        string progressMessage)
    {
        if (!CanConnect)
        {
            return;
        }

        IsBusy = true;
        Status = progressMessage;
        StateChanged?.Invoke();

        try
        {
            await InitializeServicesAsync();

            if (this == null)
            {
                return;
            }

            var session = await connect();

            if (this == null)
            {
                await session.LeaveAsync();
                return;
            }

            _session = session;
            _session.Changed += HandleSessionChanged;

            Status = "방에 접속했습니다.";
        }
        catch (Exception exception)
        {
            if (this != null)
            {
                Status = $"접속 실패: {exception.Message}";
                Debug.LogException(exception);
            }
        }
        finally
        {
            if (this != null)
            {
                IsBusy = false;
                StateChanged?.Invoke();
            }
        }
    }

    public Task CreateRoomAsync()
    {
        var options = new SessionOptions
        {
            Name = "Triplet",
            MaxPlayers = NetworkSessionController.MaxPlayers,
            IsPrivate = true
        }.WithRelayNetwork();

        return ConnectAsync(
            async () =>
                await MultiplayerService.Instance.CreateSessionAsync(options),
            "방을 만드는 중입니다...");
    }

    public Task JoinRoomAsync(string roomCode)
    {
        if (string.IsNullOrWhiteSpace(roomCode))
        {
            Status = "참가 코드를 입력하세요.";
            StateChanged?.Invoke();
            return Task.CompletedTask;
        }

        string normalizedCode = roomCode.Trim().ToUpperInvariant();

        return ConnectAsync(
            () => MultiplayerService.Instance
                .JoinSessionByCodeAsync(normalizedCode),
            "방에 참가하는 중입니다...");
    }

    private void Awake()
    {
        _networkManager.OnConnectionEvent += HandleConnectionEvent;
    }

    private void OnDestroy()
    {
        if (_networkManager != null)
        {
            _networkManager.OnConnectionEvent -= HandleConnectionEvent;
        }

        if (_session != null)
        {
            _session.Changed -= HandleSessionChanged;
        }
    }
}