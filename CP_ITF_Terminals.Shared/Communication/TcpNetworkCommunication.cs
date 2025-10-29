using System.Net.Sockets;
using System.Text;
using CP_ITF_Terminals.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace CP_ITF_Terminals.Shared.Communication;

/// <summary>
/// Реализация TCP сетевой связи для терминала
/// </summary>
public class TcpNetworkCommunication : INetworkCommunication
{
    private readonly ILogger<TcpNetworkCommunication> _logger;
    private TcpClient? _tcpClient;
    private NetworkStream? _networkStream;
    private CancellationTokenSource? _cancellationTokenSource;
    private Task? _receiveTask;
    private bool _disposed;
    private NetworkStatus _currentStatus = NetworkStatus.Disconnected;

    public bool IsConnected => _tcpClient?.Connected ?? false;
    public string Host { get; }
    public int Port { get; }

    public event EventHandler<NetworkDataReceivedEventArgs>? DataReceived;
    public event EventHandler<NetworkErrorEventArgs>? ErrorOccurred;
    public event EventHandler<NetworkStatusChangedEventArgs>? StatusChanged;

    public TcpNetworkCommunication(ILogger<TcpNetworkCommunication> logger, string host, int port)
    {
        _logger = logger;
        Host = host;
        Port = port;
        _cancellationTokenSource = new CancellationTokenSource();
    }

    public async Task<bool> ConnectAsync()
    {
        try
        {
            _logger.LogInformation("Подключение к терминалу {Host}:{Port}", Host, Port);
            SetStatus(NetworkStatus.Connecting);

            _tcpClient = new TcpClient();
            await _tcpClient.ConnectAsync(Host, Port);
            _networkStream = _tcpClient.GetStream();

            // Запустить задачу приема данных
            _receiveTask = Task.Run(ReceiveDataAsync, _cancellationTokenSource.Token);

            SetStatus(NetworkStatus.Connected);
            _logger.LogInformation("Успешно подключен к терминалу {Host}:{Port}", Host, Port);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка подключения к терминалу {Host}:{Port}", Host, Port);
            SetStatus(NetworkStatus.Error);
            OnErrorOccurred(new NetworkErrorEventArgs
            {
                ErrorCode = 1,
                ErrorMessage = $"Ошибка подключения: {ex.Message}",
                Exception = ex
            });
            return false;
        }
    }

    public async Task DisconnectAsync()
    {
        try
        {
            _logger.LogInformation("Отключение от терминала {Host}:{Port}", Host, Port);
            SetStatus(NetworkStatus.Disconnecting);

            _cancellationTokenSource?.Cancel();
            
            if (_receiveTask != null)
            {
                await _receiveTask;
            }

            _networkStream?.Close();
            _tcpClient?.Close();

            SetStatus(NetworkStatus.Disconnected);
            _logger.LogInformation("Отключен от терминала {Host}:{Port}", Host, Port);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отключения от терминала {Host}:{Port}", Host, Port);
            SetStatus(NetworkStatus.Error);
        }
    }

    public async Task<bool> SendAsync(byte[] data)
    {
        try
        {
            if (_networkStream == null || !IsConnected)
            {
                _logger.LogError("Не подключен к терминалу {Host}:{Port}", Host, Port);
                return false;
            }

            await _networkStream.WriteAsync(data, 0, data.Length);
            _logger.LogDebug("Отправлено {Length} байт в терминал {Host}:{Port}", data.Length, Host, Port);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки данных в терминал {Host}:{Port}", Host, Port);
            OnErrorOccurred(new NetworkErrorEventArgs
            {
                ErrorCode = 2,
                ErrorMessage = $"Ошибка отправки данных: {ex.Message}",
                Exception = ex
            });
            return false;
        }
    }

    public async Task<bool> SendStringAsync(string data)
    {
        var bytes = Encoding.UTF8.GetBytes(data);
        return await SendAsync(bytes);
    }

    public async Task<int> ReadAsync(byte[] buffer, int offset, int count)
    {
        try
        {
            if (_networkStream == null || !IsConnected)
            {
                _logger.LogError("Не подключен к терминалу {Host}:{Port}", Host, Port);
                return 0;
            }

            var bytesRead = await _networkStream.ReadAsync(buffer, offset, count);
            _logger.LogDebug("Прочитано {BytesRead} байт из терминала {Host}:{Port}", bytesRead, Host, Port);
            return bytesRead;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка чтения данных из терминала {Host}:{Port}", Host, Port);
            OnErrorOccurred(new NetworkErrorEventArgs
            {
                ErrorCode = 3,
                ErrorMessage = $"Ошибка чтения данных: {ex.Message}",
                Exception = ex
            });
            return 0;
        }
    }

    public async Task<string> ReadStringAsync()
    {
        try
        {
            if (_networkStream == null || !IsConnected)
            {
                _logger.LogError("Не подключен к терминалу {Host}:{Port}", Host, Port);
                return string.Empty;
            }

            var buffer = new byte[4096];
            var bytesRead = await _networkStream.ReadAsync(buffer, 0, buffer.Length);
            var data = Encoding.UTF8.GetString(buffer, 0, bytesRead);
            _logger.LogDebug("Прочитана строка из терминала {Host}:{Port}: {Data}", Host, Port, data);
            return data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка чтения строки из терминала {Host}:{Port}", Host, Port);
            OnErrorOccurred(new NetworkErrorEventArgs
            {
                ErrorCode = 4,
                ErrorMessage = $"Ошибка чтения строки: {ex.Message}",
                Exception = ex
            });
            return string.Empty;
        }
    }

    public void ClearBuffers()
    {
        try
        {
            _networkStream?.Flush();
            _logger.LogDebug("Буферы терминала {Host}:{Port} очищены", Host, Port);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка очистки буферов терминала {Host}:{Port}", Host, Port);
        }
    }

    private async Task ReceiveDataAsync()
    {
        _logger.LogInformation("Запуск приема данных от терминала {Host}:{Port}", Host, Port);

        var buffer = new byte[4096];

        while (!_cancellationTokenSource!.Token.IsCancellationRequested && IsConnected)
        {
            try
            {
                if (_networkStream == null)
                {
                    await Task.Delay(100, _cancellationTokenSource.Token);
                    continue;
                }

                var bytesRead = await _networkStream.ReadAsync(buffer, 0, buffer.Length, _cancellationTokenSource.Token);
                
                if (bytesRead > 0)
                {
                    var data = new byte[bytesRead];
                    Array.Copy(buffer, data, bytesRead);
                    var stringData = Encoding.UTF8.GetString(data);

                    OnDataReceived(new NetworkDataReceivedEventArgs
                    {
                        Data = data,
                        StringData = stringData,
                        RemoteEndPoint = _tcpClient?.Client.RemoteEndPoint as System.Net.IPEndPoint
                    });
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка приема данных от терминала {Host}:{Port}", Host, Port);
                OnErrorOccurred(new NetworkErrorEventArgs
                {
                    ErrorCode = 5,
                    ErrorMessage = $"Ошибка приема данных: {ex.Message}",
                    Exception = ex
                });
                await Task.Delay(1000, _cancellationTokenSource.Token);
            }
        }

        _logger.LogInformation("Прием данных от терминала {Host}:{Port} остановлен", Host, Port);
    }

    private void OnDataReceived(NetworkDataReceivedEventArgs e)
    {
        DataReceived?.Invoke(this, e);
    }

    private void OnErrorOccurred(NetworkErrorEventArgs e)
    {
        ErrorOccurred?.Invoke(this, e);
    }

    private void SetStatus(NetworkStatus newStatus)
    {
        if (_currentStatus != newStatus)
        {
            var previousStatus = _currentStatus;
            _currentStatus = newStatus;

            StatusChanged?.Invoke(this, new NetworkStatusChangedEventArgs
            {
                PreviousStatus = previousStatus,
                NewStatus = newStatus,
                Message = $"Статус изменен с {previousStatus} на {newStatus}"
            });
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            try
            {
                _cancellationTokenSource?.Cancel();
                _receiveTask?.Wait(5000);
                _cancellationTokenSource?.Dispose();
                _networkStream?.Dispose();
                _tcpClient?.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при освобождении ресурсов терминала {Host}:{Port}", Host, Port);
            }
            finally
            {
                _disposed = true;
            }
        }
    }
}
