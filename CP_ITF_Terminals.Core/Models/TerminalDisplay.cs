namespace CP_ITF_Terminals.Core.Models;

/// <summary>
/// Представляет содержимое дисплея терминала
/// </summary>
public class TerminalDisplay
{
    /// <summary>
    /// Строки текста дисплея
    /// </summary>
    public List<string> Lines { get; set; } = new();

    /// <summary>
    /// Заголовок дисплея
    /// </summary>
    public string? Title { get; set; }

    /// <summary>
    /// Сообщение дисплея
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Тип дисплея
    /// </summary>
    public DisplayType Type { get; set; } = DisplayType.Info;

    /// <summary>
    /// Очистить дисплей перед показом содержимого
    /// </summary>
    public bool ClearDisplay { get; set; } = true;

    /// <summary>
    /// Таймаут дисплея в секундах (0 = без таймаута)
    /// </summary>
    public int TimeoutSeconds { get; set; } = 0;

    /// <summary>
    /// Временная метка дисплея
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Дополнительные свойства дисплея
    /// </summary>
    public Dictionary<string, object> Properties { get; set; } = new();

    /// <summary>
    /// Создать простой текстовый дисплей
    /// </summary>
    public static TerminalDisplay CreateText(string text, DisplayType type = DisplayType.Info)
    {
        return new TerminalDisplay
        {
            Lines = text.Split('\n').ToList(),
            Type = type
        };
    }

    /// <summary>
    /// Создать дисплей с сообщением
    /// </summary>
    public static TerminalDisplay CreateMessage(string title, string message, DisplayType type = DisplayType.Info)
    {
        return new TerminalDisplay
        {
            Title = title,
            Message = message,
            Type = type
        };
    }

    /// <summary>
    /// Создать дисплей с ошибкой
    /// </summary>
    public static TerminalDisplay CreateError(string errorMessage)
    {
        return new TerminalDisplay
        {
            Message = errorMessage,
            Type = DisplayType.Error
        };
    }

    /// <summary>
    /// Создать дисплей с успехом
    /// </summary>
    public static TerminalDisplay CreateSuccess(string message)
    {
        return new TerminalDisplay
        {
            Message = message,
            Type = DisplayType.Success
        };
    }
}

/// <summary>
/// Типы дисплея
/// </summary>
public enum DisplayType
{
    /// <summary>
    /// Информационный дисплей
    /// </summary>
    Info,

    /// <summary>
    /// Дисплей предупреждения
    /// </summary>
    Warning,

    /// <summary>
    /// Дисплей ошибки
    /// </summary>
    Error,

    /// <summary>
    /// Дисплей успеха
    /// </summary>
    Success,

    /// <summary>
    /// Дисплей обработки
    /// </summary>
    Processing,

    /// <summary>
    /// Запрос ввода
    /// </summary>
    Input,

    /// <summary>
    /// Дисплей меню
    /// </summary>
    Menu
}
