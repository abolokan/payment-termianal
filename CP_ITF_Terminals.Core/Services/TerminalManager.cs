using System.Collections.Concurrent;
using CP_ITF_Terminals.Core.Interfaces;
using CP_ITF_Terminals.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CP_ITF_Terminals.Core.Services;

/// <summary>
/// Менеджер для управления несколькими экземплярами платежных терминалов
/// </summary>
public class TerminalManager : ITerminalManager
{
    private readonly ILogger<TerminalManager> _logger;
    private readonly ConcurrentDictionary<string, IPaymentTerminal> _terminals;
    private readonly IServiceProvider _serviceProvider;
    private bool _disposed;

    public TerminalManager(ILogger<TerminalManager> logger, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _terminals = new ConcurrentDictionary<string, IPaymentTerminal>();
    }

    /// <summary>
    /// Все зарегистрированные терминалы
    /// </summary>
    public IEnumerable<IPaymentTerminal> Terminals => _terminals.Values;

    /// <summary>
    /// Информация о всех терминалах
    /// </summary>
    public IEnumerable<TerminalInfo> TerminalInfos => _terminals.Values.Select(t => t.Info);

    /// <summary>
    /// Подключенные терминалы
    /// </summary>
    public IEnumerable<IPaymentTerminal> ConnectedTerminals => _terminals.Values.Where(t => t.IsConnected);

    /// <summary>
    /// Активные терминалы
    /// </summary>
    public IEnumerable<IPaymentTerminal> ActiveTerminals => _terminals.Values.Where(t => t.IsActive);

    /// <summary>
    /// Событие добавления терминала
    /// </summary>
    public event EventHandler<TerminalInfo>? TerminalAdded;

    /// <summary>
    /// Событие удаления терминала
    /// </summary>
    public event EventHandler<TerminalInfo>? TerminalRemoved;

    /// <summary>
    /// Событие изменения статуса терминала
    /// </summary>
    public event EventHandler<TerminalStatusChangedEventArgs>? TerminalStatusChanged;

    /// <summary>
    /// Событие ошибки терминала
    /// </summary>
    public event EventHandler<TerminalErrorEventArgs>? TerminalError;

    public bool AddTerminal(IPaymentTerminal terminal)
    {
        if (terminal == null)
        {
            _logger.LogError("Нельзя добавить null терминал");
            return false;
        }

        try
        {
            if (_terminals.TryAdd(terminal.Info.Id, terminal))
            {
                // Подписаться на события терминала
                terminal.StatusChanged += OnTerminalStatusChanged;
                terminal.ErrorOccurred += OnTerminalError;

                _logger.LogInformation("Терминал {TerminalId} добавлен", terminal.Info.Id);
                TerminalAdded?.Invoke(this, terminal.Info);
                return true;
            }
            else
            {
                _logger.LogWarning("Терминал {TerminalId} уже существует", terminal.Info.Id);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка добавления терминала {TerminalId}", terminal.Info.Id);
            return false;
        }
    }

    public bool RemoveTerminal(string terminalId)
    {
        if (string.IsNullOrEmpty(terminalId))
        {
            _logger.LogError("Идентификатор терминала не может быть пустым");
            return false;
        }

        try
        {
            if (_terminals.TryRemove(terminalId, out var terminal))
            {
                // Отписаться от событий терминала
                terminal.StatusChanged -= OnTerminalStatusChanged;
                terminal.ErrorOccurred -= OnTerminalError;

                // Освободить ресурсы терминала
                terminal.Dispose();

                _logger.LogInformation("Терминал {TerminalId} удален", terminalId);
                TerminalRemoved?.Invoke(this, terminal.Info);
                return true;
            }
            else
            {
                _logger.LogWarning("Терминал {TerminalId} не найден", terminalId);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка удаления терминала {TerminalId}", terminalId);
            return false;
        }
    }

    public IPaymentTerminal? GetTerminal(string terminalId)
    {
        if (string.IsNullOrEmpty(terminalId))
        {
            _logger.LogError("Идентификатор терминала не может быть пустым");
            return null;
        }

        _terminals.TryGetValue(terminalId, out var terminal);
        return terminal;
    }

    public async Task InitializeAllAsync()
    {
        _logger.LogInformation("Инициализация всех терминалов");

        var tasks = _terminals.Values.Select(async terminal =>
        {
            try
            {
                var success = await terminal.InitializeAsync();
                if (!success)
                {
                    _logger.LogError("Ошибка инициализации терминала {TerminalId}", terminal.Info.Id);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Исключение при инициализации терминала {TerminalId}", terminal.Info.Id);
            }
        });

        await Task.WhenAll(tasks);
        _logger.LogInformation("Инициализация всех терминалов завершена");
    }

    public async Task ConnectAllAsync()
    {
        _logger.LogInformation("Подключение всех терминалов");

        var tasks = _terminals.Values.Select(async terminal =>
        {
            try
            {
                var success = await terminal.ConnectAsync();
                if (!success)
                {
                    _logger.LogError("Ошибка подключения терминала {TerminalId}", terminal.Info.Id);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Исключение при подключении терминала {TerminalId}", terminal.Info.Id);
            }
        });

        await Task.WhenAll(tasks);
        _logger.LogInformation("Подключение всех терминалов завершено");
    }

    public async Task DisconnectAllAsync()
    {
        _logger.LogInformation("Отключение всех терминалов");

        var tasks = _terminals.Values.Select(async terminal =>
        {
            try
            {
                await terminal.DisconnectAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Исключение при отключении терминала {TerminalId}", terminal.Info.Id);
            }
        });

        await Task.WhenAll(tasks);
        _logger.LogInformation("Отключение всех терминалов завершено");
    }

    public async Task StartAllAsync()
    {
        _logger.LogInformation("Запуск всех терминалов");

        var tasks = _terminals.Values.Select(async terminal =>
        {
            try
            {
                var success = await terminal.StartAsync();
                if (!success)
                {
                    _logger.LogError("Ошибка запуска терминала {TerminalId}", terminal.Info.Id);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Исключение при запуске терминала {TerminalId}", terminal.Info.Id);
            }
        });

        await Task.WhenAll(tasks);
        _logger.LogInformation("Запуск всех терминалов завершен");
    }

    public async Task StopAllAsync()
    {
        _logger.LogInformation("Остановка всех терминалов");

        var tasks = _terminals.Values.Select(async terminal =>
        {
            try
            {
                await terminal.StopAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Исключение при остановке терминала {TerminalId}", terminal.Info.Id);
            }
        });

        await Task.WhenAll(tasks);
        _logger.LogInformation("Остановка всех терминалов завершена");
    }

    public async Task<PaymentTransaction> ProcessTransactionAsync(string terminalId, decimal amount, string currency = "RUB", TransactionType transactionType = TransactionType.Sale)
    {
        var terminal = GetTerminal(terminalId);
        if (terminal == null)
        {
            _logger.LogError("Терминал {TerminalId} не найден", terminalId);
            return new PaymentTransaction
            {
                TransactionId = Guid.NewGuid().ToString(),
                Amount = amount,
                Currency = currency,
                Type = transactionType,
                Status = TransactionStatus.Failed,
                ErrorMessage = "Терминал не найден",
                Timestamp = DateTime.UtcNow
            };
        }

        try
        {
            _logger.LogInformation("Обработка транзакции на терминале {TerminalId}: {Amount} {Currency}", terminalId, amount, currency);
            return await terminal.ProcessTransactionAsync(amount, currency, transactionType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка обработки транзакции на терминале {TerminalId}", terminalId);
            return new PaymentTransaction
            {
                TransactionId = Guid.NewGuid().ToString(),
                Amount = amount,
                Currency = currency,
                Type = transactionType,
                Status = TransactionStatus.Failed,
                ErrorMessage = ex.Message,
                Timestamp = DateTime.UtcNow
            };
        }
    }

    public async Task<bool> CancelTransactionAsync(string terminalId)
    {
        var terminal = GetTerminal(terminalId);
        if (terminal == null)
        {
            _logger.LogError("Терминал {TerminalId} не найден", terminalId);
            return false;
        }

        try
        {
            _logger.LogInformation("Отмена транзакции на терминале {TerminalId}", terminalId);
            return await terminal.CancelTransactionAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отмены транзакции на терминале {TerminalId}", terminalId);
            return false;
        }
    }

    private void OnTerminalStatusChanged(object? sender, TerminalStatusChangedEventArgs e)
    {
        _logger.LogDebug("Статус терминала {TerminalId} изменен: {PreviousStatus} -> {NewStatus}", 
            e.TerminalId, e.PreviousStatus, e.NewStatus);
        
        TerminalStatusChanged?.Invoke(this, e);
    }

    private void OnTerminalError(object? sender, TerminalErrorEventArgs e)
    {
        _logger.LogError("Ошибка терминала {TerminalId}: {ErrorMessage}", e.TerminalId, e.ErrorMessage);
        
        TerminalError?.Invoke(this, e);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            try
            {
                _logger.LogInformation("Освобождение ресурсов менеджера терминалов");

                // Остановить и освободить все терминалы
                var tasks = _terminals.Values.Select(async terminal =>
                {
                    try
                    {
                        await terminal.StopAsync();
                        terminal.Dispose();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Ошибка при освобождении ресурсов терминала {TerminalId}", terminal.Info.Id);
                    }
                });

                Task.WaitAll(tasks.ToArray(), TimeSpan.FromSeconds(10));
                _terminals.Clear();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при освобождении ресурсов менеджера терминалов");
            }
            finally
            {
                _disposed = true;
            }
        }
    }
}
