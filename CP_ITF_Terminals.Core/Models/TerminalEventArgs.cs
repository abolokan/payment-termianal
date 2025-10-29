namespace CP_ITF_Terminals.Core.Models;

/// <summary>
/// Аргументы события изменения статуса терминала
/// </summary>
public class TerminalStatusChangedEventArgs : EventArgs
{
    /// <summary>
    /// Идентификатор терминала
    /// </summary>
    public string TerminalId { get; set; } = string.Empty;

    /// <summary>
    /// Предыдущий статус
    /// </summary>
    public TerminalStatus PreviousStatus { get; set; }

    /// <summary>
    /// Новый статус
    /// </summary>
    public TerminalStatus NewStatus { get; set; }

    /// <summary>
    /// Временная метка изменения
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Дополнительная информация о изменении
    /// </summary>
    public string? Message { get; set; }
}

/// <summary>
/// Аргументы события ошибки терминала
/// </summary>
public class TerminalErrorEventArgs : EventArgs
{
    /// <summary>
    /// Идентификатор терминала
    /// </summary>
    public string TerminalId { get; set; } = string.Empty;

    /// <summary>
    /// Код ошибки
    /// </summary>
    public int ErrorCode { get; set; }

    /// <summary>
    /// Сообщение об ошибке
    /// </summary>
    public string ErrorMessage { get; set; } = string.Empty;

    /// <summary>
    /// Временная метка ошибки
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Исключение, если доступно
    /// </summary>
    public Exception? Exception { get; set; }

    /// <summary>
    /// Дополнительные данные об ошибке
    /// </summary>
    public Dictionary<string, object> AdditionalData { get; set; } = new();
}

/// <summary>
/// Статусы терминала
/// </summary>
public enum TerminalStatus
{
    /// <summary>
    /// Выключен
    /// </summary>
    Off,

    /// <summary>
    /// Инициализация
    /// </summary>
    Initializing,

    /// <summary>
    /// Простой
    /// </summary>
    Idle,

    /// <summary>
    /// Подключение
    /// </summary>
    Connecting,

    /// <summary>
    /// Подключен
    /// </summary>
    Connected,

    /// <summary>
    /// Активен
    /// </summary>
    Active,

    /// <summary>
    /// Обработка транзакции
    /// </summary>
    Processing,

    /// <summary>
    /// Ошибка
    /// </summary>
    Error,

    /// <summary>
    /// Отключение
    /// </summary>
    Disconnecting
}
