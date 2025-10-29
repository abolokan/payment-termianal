using System.Text;
using CP_ITF_Terminals.Core.Interfaces;
using CP_ITF_Terminals.Core.Models;
using CP_ITF_Terminals.Shared.Communication;
using CP_ITF_Terminals.Shared.Utils;
using Microsoft.Extensions.Logging;

namespace CP_ITF_Terminals.Shared.Terminals;

/// <summary>
/// Реализация сетевого платежного терминала Ingenico Self/4000
/// </summary>
public class NetworkIngenicoTerminal : IPaymentTerminal
{
    private readonly ILogger<NetworkIngenicoTerminal> _logger;
    private readonly INetworkCommunication _networkCommunication;
    private readonly CancellationTokenSource _cancellationTokenSource;
    private Task? _monitoringTask;
    private bool _disposed;
    private TerminalStatus _currentStatus = TerminalStatus.Off;

    public TerminalInfo Info { get; private set; }
    public bool IsConnected => _networkCommunication.IsConnected;
    public bool IsActive => _monitoringTask?.Status == TaskStatus.Running;

    public event EventHandler<PaymentTransaction>? TransactionCompleted;
    public event EventHandler<TerminalStatusChangedEventArgs>? StatusChanged;
    public event EventHandler<TerminalErrorEventArgs>? ErrorOccurred;
    public event EventHandler<TerminalDisplay>? DisplayChanged;

    public NetworkIngenicoTerminal(
        ILogger<NetworkIngenicoTerminal> logger,
        INetworkCommunication networkCommunication,
        string host,
        int port)
    {
        _logger = logger;
        _networkCommunication = networkCommunication;
        _cancellationTokenSource = new CancellationTokenSource();

        Info = new TerminalInfo
        {
            Id = Guid.NewGuid().ToString(),
            Name = "Ingenico Self/4000 Terminal (Network)",
            Type = TerminalType.Network,
            ConnectionString = $"{host}:{port}",
            Model = "Self/4000",
            FirmwareVersion = "Unknown"
        };

        _networkCommunication.DataReceived += OnDataReceived;
        _networkCommunication.ErrorOccurred += OnNetworkError;
        _networkCommunication.StatusChanged += OnNetworkStatusChanged;
    }

    public async Task<bool> InitializeAsync()
    {
        try
        {
            _logger.LogInformation("Инициализация сетевого терминала {TerminalId}", Info.Id);
            SetStatus(TerminalStatus.Initializing);

            // Подключиться к терминалу
            var connected = await _networkCommunication.ConnectAsync();
            if (!connected)
            {
                SetStatus(TerminalStatus.Error);
                return false;
            }

            // Отправить команду инициализации (TCP протокол)
            var initCommand = IngenicoProtocol.CreateTcpCommand(IngenicoProtocol.TcpCommands.POS_DISPLAY, 0, "Инициализация терминала...");
            var sent = await _networkCommunication.SendStringAsync(initCommand);
            if (!sent)
            {
                SetStatus(TerminalStatus.Error);
                return false;
            }

            // Ждать ответ
            await Task.Delay(1000, _cancellationTokenSource.Token);

            SetStatus(TerminalStatus.Idle);
            _logger.LogInformation("Сетевой терминал {TerminalId} успешно инициализирован", Info.Id);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка инициализации сетевого терминала {TerminalId}", Info.Id);
            SetStatus(TerminalStatus.Error);
            OnErrorOccurred(new TerminalErrorEventArgs
            {
                TerminalId = Info.Id,
                ErrorCode = 1,
                ErrorMessage = $"Ошибка инициализации: {ex.Message}",
                Exception = ex
            });
            return false;
        }
    }

    public async Task<bool> ConnectAsync()
    {
        try
        {
            _logger.LogInformation("Подключение к сетевому терминалу {TerminalId}", Info.Id);
            SetStatus(TerminalStatus.Connecting);

            if (!IsConnected)
            {
                var connected = await _networkCommunication.ConnectAsync();
                if (!connected)
                {
                    SetStatus(TerminalStatus.Error);
                    return false;
                }
            }

            SetStatus(TerminalStatus.Connected);
            _logger.LogInformation("Сетевой терминал {TerminalId} успешно подключен", Info.Id);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка подключения к сетевому терминалу {TerminalId}", Info.Id);
            SetStatus(TerminalStatus.Error);
            OnErrorOccurred(new TerminalErrorEventArgs
            {
                TerminalId = Info.Id,
                ErrorCode = 2,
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
            _logger.LogInformation("Отключение от сетевого терминала {TerminalId}", Info.Id);
            SetStatus(TerminalStatus.Disconnecting);

            await _networkCommunication.DisconnectAsync();
            SetStatus(TerminalStatus.Off);

            _logger.LogInformation("Сетевой терминал {TerminalId} отключен", Info.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отключения от сетевого терминала {TerminalId}", Info.Id);
            SetStatus(TerminalStatus.Error);
        }
    }

    public async Task<bool> StartAsync()
    {
        try
        {
            _logger.LogInformation("Запуск сетевого терминала {TerminalId}", Info.Id);

            if (!IsConnected)
            {
                var connected = await ConnectAsync();
                if (!connected)
                {
                    return false;
                }
            }

            // Запустить мониторинг
            _monitoringTask = Task.Run(MonitorTerminalAsync, _cancellationTokenSource.Token);
            SetStatus(TerminalStatus.Active);

            _logger.LogInformation("Сетевой терминал {TerminalId} запущен", Info.Id);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка запуска сетевого терминала {TerminalId}", Info.Id);
            SetStatus(TerminalStatus.Error);
            return false;
        }
    }

    public async Task StopAsync()
    {
        try
        {
            _logger.LogInformation("Остановка сетевого терминала {TerminalId}", Info.Id);

            _cancellationTokenSource.Cancel();
            if (_monitoringTask != null)
            {
                await _monitoringTask;
            }

            SetStatus(TerminalStatus.Idle);
            _logger.LogInformation("Сетевой терминал {TerminalId} остановлен", Info.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка остановки сетевого терминала {TerminalId}", Info.Id);
        }
    }

    public async Task<PaymentTransaction> ProcessTransactionAsync(decimal amount, string currency = "RUB", TransactionType transactionType = TransactionType.Sale)
    {
        var transaction = new PaymentTransaction
        {
            TransactionId = Guid.NewGuid().ToString(),
            Amount = amount,
            Currency = currency,
            Type = transactionType,
            Status = TransactionStatus.Initiated,
            Timestamp = DateTime.UtcNow
        };

        try
        {
            _logger.LogInformation("Обработка транзакции {TransactionId} на сетевом терминале {TerminalId}: {Amount} {Currency}", 
                transaction.TransactionId, Info.Id, amount, currency);

            SetStatus(TerminalStatus.Processing);

            // Создать TCP команду в зависимости от типа транзакции
            string command;
            switch (transactionType)
            {
                case TransactionType.Sale:
                    command = IngenicoProtocol.CreateTcpCommand(IngenicoProtocol.TcpCommands.POS_DISPLAY, 0, 
                        $"Обработка платежа: {amount:F2} {currency}");
                    break;
                case TransactionType.Refund:
                    command = IngenicoProtocol.CreateTcpCommand(IngenicoProtocol.TcpCommands.POS_DISPLAY, 0, 
                        $"Обработка возврата: {amount:F2} {currency}");
                    break;
                default:
                    throw new NotSupportedException($"Тип транзакции {transactionType} не поддерживается");
            }

            // Отправить команду
            var sent = await _networkCommunication.SendStringAsync(command);
            if (!sent)
            {
                transaction.Status = TransactionStatus.Failed;
                transaction.ErrorMessage = "Ошибка отправки команды";
                return transaction;
            }

            // Ждать ответ (в реальной реализации здесь должна быть более сложная логика)
            await Task.Delay(2000, _cancellationTokenSource.Token);

            // В реальной реализации здесь должен быть парсинг ответа от терминала
            transaction.Status = TransactionStatus.Approved;
            transaction.AuthCode = "AUTH123";
            transaction.ReferenceNumber = "REF456";

            TransactionCompleted?.Invoke(this, transaction);
            SetStatus(TerminalStatus.Active);

            _logger.LogInformation("Транзакция {TransactionId} успешно обработана", transaction.TransactionId);
            return transaction;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка обработки транзакции {TransactionId}", transaction.TransactionId);
            transaction.Status = TransactionStatus.Failed;
            transaction.ErrorMessage = ex.Message;
            SetStatus(TerminalStatus.Error);
            return transaction;
        }
    }

    public async Task<bool> CancelTransactionAsync()
    {
        try
        {
            _logger.LogInformation("Отмена транзакции на сетевом терминале {TerminalId}", Info.Id);

            var cancelCommand = IngenicoProtocol.CreateTcpCommand(IngenicoProtocol.TcpCommands.POS_DISPLAY, 0, "Отмена транзакции...");
            var sent = await _networkCommunication.SendStringAsync(cancelCommand);
            
            if (sent)
            {
                await Task.Delay(1000, _cancellationTokenSource.Token);
                SetStatus(TerminalStatus.Active);
            }

            return sent;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отмены транзакции на сетевом терминале {TerminalId}", Info.Id);
            return false;
        }
    }

    public async Task<bool> DisplayAsync(TerminalDisplay display)
    {
        try
        {
            _logger.LogDebug("Отображение на сетевом терминале {TerminalId}: {Message}", Info.Id, display.Message);

            var displayCommand = IngenicoProtocol.CreateTcpCommand(IngenicoProtocol.TcpCommands.POS_DISPLAY, 0, display.Message ?? string.Empty);
            var sent = await _networkCommunication.SendStringAsync(displayCommand);
            
            if (sent)
            {
                DisplayChanged?.Invoke(this, display);
            }

            return sent;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отображения на сетевом терминале {TerminalId}", Info.Id);
            return false;
        }
    }

    public async Task<bool> ClearDisplayAsync()
    {
        try
        {
            _logger.LogDebug("Очистка дисплея сетевого терминала {TerminalId}", Info.Id);

            var clearCommand = IngenicoProtocol.CreateTcpCommand(IngenicoProtocol.TcpCommands.POS_DISPLAY, 0, "");
            return await _networkCommunication.SendStringAsync(clearCommand);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка очистки дисплея сетевого терминала {TerminalId}", Info.Id);
            return false;
        }
    }

    public async Task<Dictionary<string, object>> GetStatusAsync()
    {
        var status = new Dictionary<string, object>
        {
            ["TerminalId"] = Info.Id,
            ["IsConnected"] = IsConnected,
            ["IsActive"] = IsActive,
            ["CurrentStatus"] = _currentStatus.ToString(),
            ["Host"] = Info.ConnectionString.Split(':')[0],
            ["Port"] = Info.ConnectionString.Split(':')[1],
            ["Model"] = Info.Model,
            ["FirmwareVersion"] = Info.FirmwareVersion
        };

        return await Task.FromResult(status);
    }

    public async Task<Dictionary<string, object>> GetSettingsAsync()
    {
        var settings = new Dictionary<string, object>
        {
            ["Host"] = Info.ConnectionString.Split(':')[0],
            ["Port"] = Info.ConnectionString.Split(':')[1],
            ["Protocol"] = "TCP",
            ["ConnectionTimeout"] = 30000,
            ["ReadTimeout"] = 5000,
            ["WriteTimeout"] = 5000
        };

        return await Task.FromResult(settings);
    }

    public async Task<bool> SetSettingAsync(string key, object value)
    {
        _logger.LogInformation("Установка настройки {Key} = {Value} для сетевого терминала {TerminalId}", key, value, Info.Id);
        
        // В реальной реализации здесь должна быть логика применения настроек
        return await Task.FromResult(true);
    }

    private async Task MonitorTerminalAsync()
    {
        _logger.LogInformation("Запуск мониторинга сетевого терминала {TerminalId}", Info.Id);

        while (!_cancellationTokenSource.Token.IsCancellationRequested)
        {
            try
            {
                // В реальной реализации здесь должна быть логика мониторинга состояния терминала
                await Task.Delay(1000, _cancellationTokenSource.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка в мониторинге сетевого терминала {TerminalId}", Info.Id);
                await Task.Delay(5000, _cancellationTokenSource.Token);
            }
        }

        _logger.LogInformation("Мониторинг сетевого терминала {TerminalId} остановлен", Info.Id);
    }

    private void OnDataReceived(object? sender, NetworkDataReceivedEventArgs e)
    {
        try
        {
            _logger.LogDebug("Получены данные от сетевого терминала {TerminalId}: {Data}", Info.Id, e.StringData);

            var response = IngenicoProtocol.ParseResponse(e.StringData);
            if (response.Success)
            {
                _logger.LogDebug("Получен успешный ответ от сетевого терминала {TerminalId}: {Command}", Info.Id, response.Command);
            }
            else
            {
                _logger.LogWarning("Получен ответ с ошибкой от сетевого терминала {TerminalId}: {Error}", Info.Id, response.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка обработки данных от сетевого терминала {TerminalId}", Info.Id);
        }
    }

    private void OnNetworkError(object? sender, NetworkErrorEventArgs e)
    {
        _logger.LogError("Ошибка сетевой связи с терминалом {TerminalId}: {Error}", Info.Id, e.ErrorMessage);
        
        OnErrorOccurred(new TerminalErrorEventArgs
        {
            TerminalId = Info.Id,
            ErrorCode = e.ErrorCode,
            ErrorMessage = e.ErrorMessage,
            Exception = e.Exception
        });
    }

    private void OnNetworkStatusChanged(object? sender, NetworkStatusChangedEventArgs e)
    {
        _logger.LogDebug("Статус сетевого подключения терминала {TerminalId} изменен: {PreviousStatus} -> {NewStatus}", 
            Info.Id, e.PreviousStatus, e.NewStatus);
    }

    private void SetStatus(TerminalStatus newStatus)
    {
        if (_currentStatus != newStatus)
        {
            var previousStatus = _currentStatus;
            _currentStatus = newStatus;

            StatusChanged?.Invoke(this, new TerminalStatusChangedEventArgs
            {
                TerminalId = Info.Id,
                PreviousStatus = previousStatus,
                NewStatus = newStatus,
                Message = $"Статус изменен с {previousStatus} на {newStatus}"
            });
        }
    }

    private void OnErrorOccurred(TerminalErrorEventArgs e)
    {
        ErrorOccurred?.Invoke(this, e);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            try
            {
                _cancellationTokenSource.Cancel();
                _monitoringTask?.Wait(5000);
                _cancellationTokenSource.Dispose();
                _networkCommunication.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при освобождении ресурсов сетевого терминала {TerminalId}", Info.Id);
            }
            finally
            {
                _disposed = true;
            }
        }
    }
}
