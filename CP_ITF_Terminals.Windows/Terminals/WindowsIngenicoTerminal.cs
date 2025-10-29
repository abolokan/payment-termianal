using System.Text;
using CP_ITF_Terminals.Core.Interfaces;
using CP_ITF_Terminals.Core.Models;
using CP_ITF_Terminals.Windows.Communication;
using CP_ITF_Terminals.Shared.Utils;
using Microsoft.Extensions.Logging;

namespace CP_ITF_Terminals.Windows.Terminals;

/// <summary>
/// Реализация платежного терминала Ingenico Self/4000 для Windows
/// </summary>
public class WindowsIngenicoTerminal : IPaymentTerminal
{
    private readonly ILogger<WindowsIngenicoTerminal> _logger;
    private readonly ISerialCommunication _serialCommunication;
    private readonly CancellationTokenSource _cancellationTokenSource;
    private Task? _monitoringTask;
    private bool _disposed;
    private TerminalStatus _currentStatus = TerminalStatus.Off;

    public TerminalInfo Info { get; private set; }
    public bool IsConnected => _serialCommunication.IsOpen;
    public bool IsActive => _monitoringTask?.Status == TaskStatus.Running;

    public event EventHandler<PaymentTransaction>? TransactionCompleted;
    public event EventHandler<TerminalStatusChangedEventArgs>? StatusChanged;
    public event EventHandler<TerminalErrorEventArgs>? ErrorOccurred;
    public event EventHandler<TerminalDisplay>? DisplayChanged;

    public WindowsIngenicoTerminal(
        ILogger<WindowsIngenicoTerminal> logger,
        ISerialCommunication serialCommunication,
        string portName)
    {
        _logger = logger;
        _serialCommunication = serialCommunication;
        _cancellationTokenSource = new CancellationTokenSource();

        Info = new TerminalInfo
        {
            Id = Guid.NewGuid().ToString(),
            Name = "Ingenico Self/4000 Terminal (Windows)",
            Type = TerminalType.Ingenico,
            ConnectionString = portName,
            Model = "Self/4000",
            FirmwareVersion = "Unknown"
        };

        _serialCommunication.DataReceived += OnDataReceived;
        _serialCommunication.ErrorOccurred += OnSerialError;
    }

    public async Task<bool> InitializeAsync()
    {
        try
        {
            _logger.LogInformation("Инициализация терминала {TerminalId}", Info.Id);
            SetStatus(TerminalStatus.Initializing);

            // Открыть последовательный порт
            var connected = await _serialCommunication.OpenAsync();
            if (!connected)
            {
                SetStatus(TerminalStatus.Error);
                return false;
            }

            // Отправить команду инициализации
            var initCommand = IngenicoProtocol.CreateCommand(IngenicoProtocol.Commands.INIT);
            var sent = await _serialCommunication.SendStringAsync(initCommand);
            if (!sent)
            {
                SetStatus(TerminalStatus.Error);
                return false;
            }

            // Ждать ответ
            await Task.Delay(1000, _cancellationTokenSource.Token);

            SetStatus(TerminalStatus.Idle);
            _logger.LogInformation("Терминал {TerminalId} успешно инициализирован", Info.Id);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка инициализации терминала {TerminalId}", Info.Id);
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
            _logger.LogInformation("Подключение к терминалу {TerminalId}", Info.Id);
            SetStatus(TerminalStatus.Connecting);

            if (!IsConnected)
            {
                var connected = await _serialCommunication.OpenAsync();
                if (!connected)
                {
                    SetStatus(TerminalStatus.Error);
                    return false;
                }
            }

            SetStatus(TerminalStatus.Connected);
            _logger.LogInformation("Терминал {TerminalId} успешно подключен", Info.Id);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка подключения к терминалу {TerminalId}", Info.Id);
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
            _logger.LogInformation("Отключение от терминала {TerminalId}", Info.Id);
            SetStatus(TerminalStatus.Disconnecting);

            await _serialCommunication.CloseAsync();
            SetStatus(TerminalStatus.Off);

            _logger.LogInformation("Терминал {TerminalId} отключен", Info.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отключения от терминала {TerminalId}", Info.Id);
            SetStatus(TerminalStatus.Error);
        }
    }

    public async Task<bool> StartAsync()
    {
        try
        {
            _logger.LogInformation("Запуск терминала {TerminalId}", Info.Id);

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

            _logger.LogInformation("Терминал {TerminalId} запущен", Info.Id);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка запуска терминала {TerminalId}", Info.Id);
            SetStatus(TerminalStatus.Error);
            return false;
        }
    }

    public async Task StopAsync()
    {
        try
        {
            _logger.LogInformation("Остановка терминала {TerminalId}", Info.Id);

            _cancellationTokenSource.Cancel();
            if (_monitoringTask != null)
            {
                await _monitoringTask;
            }

            SetStatus(TerminalStatus.Idle);
            _logger.LogInformation("Терминал {TerminalId} остановлен", Info.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка остановки терминала {TerminalId}", Info.Id);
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
            _logger.LogInformation("Обработка транзакции {TransactionId} на терминале {TerminalId}: {Amount} {Currency}", 
                transaction.TransactionId, Info.Id, amount, currency);

            SetStatus(TerminalStatus.Processing);

            // Создать команду в зависимости от типа транзакции
            string command;
            switch (transactionType)
            {
                case TransactionType.Sale:
                    command = IngenicoProtocol.CreateDebitCommand(amount, currency, transaction.TransactionId);
                    break;
                case TransactionType.Refund:
                    command = IngenicoProtocol.CreateCreditCommand(amount, currency, transaction.TransactionId);
                    break;
                default:
                    throw new NotSupportedException($"Тип транзакции {transactionType} не поддерживается");
            }

            // Отправить команду
            var sent = await _serialCommunication.SendStringAsync(command);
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
            _logger.LogInformation("Отмена транзакции на терминале {TerminalId}", Info.Id);

            var cancelCommand = IngenicoProtocol.CreateCommand(IngenicoProtocol.Commands.CANCEL);
            var sent = await _serialCommunication.SendStringAsync(cancelCommand);
            
            if (sent)
            {
                await Task.Delay(1000, _cancellationTokenSource.Token);
                SetStatus(TerminalStatus.Active);
            }

            return sent;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отмены транзакции на терминале {TerminalId}", Info.Id);
            return false;
        }
    }

    public async Task<bool> DisplayAsync(TerminalDisplay display)
    {
        try
        {
            _logger.LogDebug("Отображение на терминале {TerminalId}: {Message}", Info.Id, display.Message);

            var displayCommand = IngenicoProtocol.CreateDisplayCommand(display.Message ?? string.Empty);
            var sent = await _serialCommunication.SendStringAsync(displayCommand);
            
            if (sent)
            {
                DisplayChanged?.Invoke(this, display);
            }

            return sent;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отображения на терминале {TerminalId}", Info.Id);
            return false;
        }
    }

    public async Task<bool> ClearDisplayAsync()
    {
        try
        {
            _logger.LogDebug("Очистка дисплея терминала {TerminalId}", Info.Id);

            var clearCommand = IngenicoProtocol.CreateCommand(IngenicoProtocol.Commands.CLEAR_DISPLAY);
            return await _serialCommunication.SendStringAsync(clearCommand);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка очистки дисплея терминала {TerminalId}", Info.Id);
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
            ["PortName"] = Info.ConnectionString,
            ["Model"] = Info.Model,
            ["FirmwareVersion"] = Info.FirmwareVersion
        };

        return await Task.FromResult(status);
    }

    public async Task<Dictionary<string, object>> GetSettingsAsync()
    {
        var settings = new Dictionary<string, object>
        {
            ["PortName"] = Info.ConnectionString,
            ["BaudRate"] = 9600,
            ["DataBits"] = 8,
            ["Parity"] = "None",
            ["StopBits"] = "One",
            ["FlowControl"] = "None"
        };

        return await Task.FromResult(settings);
    }

    public async Task<bool> SetSettingAsync(string key, object value)
    {
        _logger.LogInformation("Установка настройки {Key} = {Value} для терминала {TerminalId}", key, value, Info.Id);
        
        // В реальной реализации здесь должна быть логика применения настроек
        return await Task.FromResult(true);
    }

    private async Task MonitorTerminalAsync()
    {
        _logger.LogInformation("Запуск мониторинга терминала {TerminalId}", Info.Id);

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
                _logger.LogError(ex, "Ошибка в мониторинге терминала {TerminalId}", Info.Id);
                await Task.Delay(5000, _cancellationTokenSource.Token);
            }
        }

        _logger.LogInformation("Мониторинг терминала {TerminalId} остановлен", Info.Id);
    }

    private void OnDataReceived(object? sender, SerialDataReceivedEventArgs e)
    {
        try
        {
            _logger.LogDebug("Получены данные от терминала {TerminalId}: {Data}", Info.Id, e.StringData);

            var response = IngenicoProtocol.ParseResponse(e.StringData);
            if (response.Success)
            {
                _logger.LogDebug("Получен успешный ответ от терминала {TerminalId}: {Command}", Info.Id, response.Command);
            }
            else
            {
                _logger.LogWarning("Получен ответ с ошибкой от терминала {TerminalId}: {Error}", Info.Id, response.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка обработки данных от терминала {TerminalId}", Info.Id);
        }
    }

    private void OnSerialError(object? sender, SerialErrorEventArgs e)
    {
        _logger.LogError("Ошибка связи с терминалом {TerminalId}: {Error}", Info.Id, e.ErrorMessage);
        
        OnErrorOccurred(new TerminalErrorEventArgs
        {
            TerminalId = Info.Id,
            ErrorCode = e.ErrorCode,
            ErrorMessage = e.ErrorMessage,
            Exception = e.Exception
        });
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
                _serialCommunication.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при освобождении ресурсов терминала {TerminalId}", Info.Id);
            }
            finally
            {
                _disposed = true;
            }
        }
    }
}
