namespace CP_ITF_Terminals.Core.Interfaces;

/// <summary>
/// Интерфейс для последовательной связи с терминалом
/// </summary>
public interface ISerialCommunication : IDisposable
{
    /// <summary>
    /// Открыт ли порт
    /// </summary>
    bool IsOpen { get; }

    /// <summary>
    /// Имя порта
    /// </summary>
    string PortName { get; }

    /// <summary>
    /// Скорость передачи данных
    /// </summary>
    int BaudRate { get; }

    /// <summary>
    /// Событие получения данных
    /// </summary>
    event EventHandler<SerialDataReceivedEventArgs>? DataReceived;

    /// <summary>
    /// Событие ошибки связи
    /// </summary>
    event EventHandler<SerialErrorEventArgs>? ErrorOccurred;

    /// <summary>
    /// Открыть порт
    /// </summary>
    /// <returns>True, если порт открыт успешно</returns>
    Task<bool> OpenAsync();

    /// <summary>
    /// Закрыть порт
    /// </summary>
    /// <returns>Задача, представляющая операцию закрытия</returns>
    Task CloseAsync();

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
/// Аргументы события получения данных
/// </summary>
public class SerialDataReceivedEventArgs : EventArgs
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
}

/// <summary>
/// Аргументы события ошибки связи
/// </summary>
public class SerialErrorEventArgs : EventArgs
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
