using System.ComponentModel;

namespace CP_ITF_Terminals.Core.Models;

/// <summary>
/// Информация о платежном терминале
/// </summary>
public class TerminalInfo
{
    /// <summary>
    /// Уникальный идентификатор терминала
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Отображаемое имя терминала
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Тип терминала (USB, Network, Ingenico)
    /// </summary>
    public TerminalType Type { get; set; }

    /// <summary>
    /// Строка подключения или URL для терминала
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>
    /// Подключен ли терминал в данный момент
    /// </summary>
    public bool IsConnected { get; set; }

    /// <summary>
    /// Активен ли терминал в данный момент
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Модель и версия терминала
    /// </summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>
    /// Версия прошивки терминала
    /// </summary>
    public string FirmwareVersion { get; set; } = string.Empty;

    /// <summary>
    /// Дополнительные свойства, специфичные для типа терминала
    /// </summary>
    public Dictionary<string, object> Properties { get; set; } = new();

    /// <summary>
    /// Последнее сообщение об ошибке, если есть
    /// </summary>
    public string? LastError { get; set; }
}

/// <summary>
/// Типы поддерживаемых платежных терминалов
/// </summary>
public enum TerminalType
{
    /// <summary>
    /// USB платежный терминал
    /// </summary>
    USB,

    /// <summary>
    /// Сетевой платежный терминал (IP терминал)
    /// </summary>
    Network,

    /// <summary>
    /// Платежный терминал Ingenico Self/4000
    /// </summary>
    Ingenico
}
