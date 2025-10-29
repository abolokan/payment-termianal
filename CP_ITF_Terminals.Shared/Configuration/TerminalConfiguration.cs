using System.ComponentModel.DataAnnotations;

namespace CP_ITF_Terminals.Shared.Configuration;

/// <summary>
/// Конфигурация для терминала Ingenico Self/4000
/// </summary>
public class TerminalConfiguration
{
    /// <summary>
    /// Имя последовательного порта (например, "COM1" на Windows, "/dev/ttyUSB0" на Linux)
    /// </summary>
    [Required]
    public string PortName { get; set; } = string.Empty;

    /// <summary>
    /// Скорость передачи данных
    /// </summary>
    [Range(1200, 115200)]
    public int BaudRate { get; set; } = 9600;

    /// <summary>
    /// Количество битов данных
    /// </summary>
    [Range(5, 8)]
    public int DataBits { get; set; } = 8;

    /// <summary>
    /// Тип четности
    /// </summary>
    public ParityType Parity { get; set; } = ParityType.None;

    /// <summary>
    /// Количество стоп-битов
    /// </summary>
    public StopBitsType StopBits { get; set; } = StopBitsType.One;

    /// <summary>
    /// Тип управления потоком
    /// </summary>
    public FlowControlType FlowControl { get; set; } = FlowControlType.None;

    /// <summary>
    /// Таймаут чтения в миллисекундах
    /// </summary>
    [Range(100, 30000)]
    public int ReadTimeout { get; set; } = 5000;

    /// <summary>
    /// Таймаут записи в миллисекундах
    /// </summary>
    [Range(100, 30000)]
    public int WriteTimeout { get; set; } = 5000;

    /// <summary>
    /// Таймаут транзакции в миллисекундах
    /// </summary>
    [Range(10000, 300000)]
    public int TransactionTimeout { get; set; } = 120000;

    /// <summary>
    /// Включить отладочный режим
    /// </summary>
    public bool EnableDebug { get; set; } = false;

    /// <summary>
    /// Путь к файлу логов
    /// </summary>
    public string? LogFilePath { get; set; }

    /// <summary>
    /// Уровень логирования
    /// </summary>
    public LogLevel LogLevel { get; set; } = LogLevel.Information;

    /// <summary>
    /// Дополнительные настройки терминала
    /// </summary>
    public Dictionary<string, object> AdditionalSettings { get; set; } = new();
}

/// <summary>
/// Типы четности
/// </summary>
public enum ParityType
{
    /// <summary>
    /// Без четности
    /// </summary>
    None,

    /// <summary>
    /// Четная четность
    /// </summary>
    Even,

    /// <summary>
    /// Нечетная четность
    /// </summary>
    Odd,

    /// <summary>
    /// Маркер четности
    /// </summary>
    Mark,

    /// <summary>
    /// Пробел четности
    /// </summary>
    Space
}

/// <summary>
/// Типы стоп-битов
/// </summary>
public enum StopBitsType
{
    /// <summary>
    /// Один стоп-бит
    /// </summary>
    One,

    /// <summary>
    /// Два стоп-бита
    /// </summary>
    Two,

    /// <summary>
    /// Один с половиной стоп-бита
    /// </summary>
    OnePointFive
}

/// <summary>
/// Типы управления потоком
/// </summary>
public enum FlowControlType
{
    /// <summary>
    /// Без управления потоком
    /// </summary>
    None,

    /// <summary>
    /// Управление потоком XON/XOFF
    /// </summary>
    XOnXOff,

    /// <summary>
    /// Управление потоком RTS/CTS
    /// </summary>
    RtsCts,

    /// <summary>
    /// Управление потоком DTR/DSR
    /// </summary>
    DtrDsr
}

/// <summary>
/// Уровни логирования
/// </summary>
public enum LogLevel
{
    /// <summary>
    /// Отладочная информация
    /// </summary>
    Debug,

    /// <summary>
    /// Информация
    /// </summary>
    Information,

    /// <summary>
    /// Предупреждение
    /// </summary>
    Warning,

    /// <summary>
    /// Ошибка
    /// </summary>
    Error,

    /// <summary>
    /// Критическая ошибка
    /// </summary>
    Critical
}
