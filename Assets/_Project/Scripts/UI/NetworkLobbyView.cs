using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NetworkLobbyView : MonoBehaviour
{
    [SerializeField]
    private NetworkSessionController _sessionController;

    [SerializeField]
    private Button _createButton;

    [SerializeField]
    private Button _joinButton;

    [SerializeField]
    private TMP_InputField _roomCodeInput;

    [SerializeField]
    private TMP_Text _roomCodeText;

    [SerializeField]
    private TMP_Text _statusText;

    private void RefreshView()
    {
        bool canConnect = _sessionController.CanConnect;

        _createButton.interactable = canConnect;
        _roomCodeInput.interactable = canConnect;

        _joinButton.interactable =
            canConnect &&
            !string.IsNullOrWhiteSpace(_roomCodeInput.text);

        _roomCodeText.text = _sessionController.HasSession
            ? $"참가 코드: {_sessionController.RoomCode}"
            : "참가 코드: -";

        if (!_sessionController.HasSession)
        {
            _statusText.text = _sessionController.Status;
            return;
        }

        string role = _sessionController.IsHost ? "방장" : "참가자";

        string connection = _sessionController.IsConnected
            ? "연결 완료"
            : "연결 중...";

        _statusText.text =
            $"{role} · {connection}\n" +
            $"인원: {_sessionController.PlayerCount}" +
            $" / {NetworkSessionController.MaxPlayers}";
    }

    private void HandleRoomCodeChanged(string value)
    {
        RefreshView();
    }

    private async void HandleCreateClicked()
    {
        await _sessionController.CreateRoomAsync();
    }

    private async void HandleJoinClicked()
    {
        await _sessionController.JoinRoomAsync(_roomCodeInput.text);
    }

    private void OnEnable()
    {
        _sessionController.StateChanged += RefreshView;

        _createButton.onClick.AddListener(HandleCreateClicked);
        _joinButton.onClick.AddListener(HandleJoinClicked);

        _roomCodeInput.onValueChanged.AddListener(HandleRoomCodeChanged);

        RefreshView();
    }

    private void OnDisable()
    {
        _sessionController.StateChanged -= RefreshView;

        _createButton.onClick.RemoveListener(HandleCreateClicked);
        _joinButton.onClick.RemoveListener(HandleJoinClicked);

        _roomCodeInput.onValueChanged.RemoveListener(HandleRoomCodeChanged);
    }
}