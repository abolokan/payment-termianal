using System.Net;

namespace CP_ITF_Terminals.Core.Interfaces;

/// <summary>
/// Интерфейс для сетевой связи с терминалом
/// </summary>
public interface INetworkCommunication : IDisposable
{
    /// <summary>
    /// Подключен ли к терминалу
    /// </summary>
    bool IsConnected { get; }

    /// <summary>
    /// IP адрес терминала
    /// </summary>
    string Host { get; }

    /// <summary>
    /// Порт терминала
    /// </summary>
    int Port { get; }

    /// <summary>
    /// Событие получения данных
    /// </summary>
    event EventHandler<NetworkDataReceivedEventArgs>? DataReceived;

    /// <summary>
    /// Событие ошибки связи
    /// </summary>
    event EventHandler<NetworkErrorEventArgs>? ErrorOccurred;

    /// <summary>
    /// Событие изменения статуса подключения
    /// </summary>
    event EventHandler<NetworkStatusChangedEventArgs>? StatusChanged;

    /// <summary>
    /// Подключиться к терминалу
    /// </summary>
    /// <returns>True, если подключение прошло успешно</returns>
    Task<bool> ConnectAsync();

    /// <summary>
    /// Отключиться от терминала
    /// </summary>
    /// <returns>Задача, представляющая операцию отключения</returns>
    Task DisconnectAsync();

    /// <summary>
    /// Отправить данные
    /// </summary>
    /// <param name="data">Данные для отправки</param>
    /// <returns>True, если данные отправлены успешно</returns>
    Task<bool> SendAsync(byte[] data);

    /// <summary>
    /// Отправить строку
    /// </summary>
    /// <param name="data">Строка для отправки</param>
    /// <returns>True, если данные отправлены успешно</returns>
    Task<bool> SendStringAsync(string data);

    /// <summary>
    /// Прочитать данные
    /// </summary>
    /// <param name="buffer">Буфер для чтения</param>
    /// <param name="offset">Смещение в буфере</param>
    /// <param name="count">Количество байтов для чтения</param>
    /// <returns>Количество прочитанных байтов</returns>
    Task<int> ReadAsync(byte[] buffer, int offset, int count);

    /// <summary>
    /// Прочитать строку
    /// </summary>
    /// <returns>Прочитанная строка</returns>
    Task<string> ReadStringAsync();

    /// <summary>
    /// Очистить буферы
    /// </summary>
    void ClearBuffers();
}

/// <summary>
/// Аргументы события получения данных по сети
/// </summary>
public class NetworkDataReceivedEventArgs : EventArgs
{
    /// <summary>
    /// Полученные данные
    /// </summary>
    public byte[] Data { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// Полученная строка
    /// </summary>
    public string StringData { get; set; } = string.Empty;

    /// <summary>
    /// Временная метка получения
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// IP адрес отправителя
    /// </summary>
    public IPEndPoint? RemoteEndPoint { get; set; }
}

/// <summary>
/// Аргументы события ошибки сетевой связи
/// </summary>
public class NetworkErrorEventArgs : EventArgs
{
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
}

/// <summary>
/// Аргументы события изменения статуса сетевого подключения
/// </summary>
public class NetworkStatusChangedEventArgs : EventArgs
{
    /// <summary>
    /// Предыдущий статус
    /// </summary>
    public NetworkStatus PreviousStatus { get; set; }

    /// <summary>
    /// Новый статус
    /// </summary>
    public NetworkStatus NewStatus { get; set; }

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
/// Статусы сетевого подключения
/// </summary>
public enum NetworkStatus
{
    /// <summary>
    /// Отключен
    /// </summary>
    Disconnected,

    /// <summary>
    /// Подключение
    /// </summary>
    Connecting,

    /// <summary>
    /// Подключен
    /// </summary>
    Connected,

    /// <summary>
    /// Отключение
    /// </summary>
    Disconnecting,

    /// <summary>
    /// Ошибка
    /// </summary>
    Error
}
