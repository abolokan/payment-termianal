using CP_ITF_Terminals.Core.Models;

namespace CP_ITF_Terminals.Core.Interfaces;

/// <summary>
/// Интерфейс для операций с платежным терминалом
/// </summary>
public interface IPaymentTerminal : IDisposable
{
    /// <summary>
    /// Информация о терминале
    /// </summary>
    TerminalInfo Info { get; }

    /// <summary>
    /// Подключен ли терминал в данный момент
    /// </summary>
    bool IsConnected { get; }

    /// <summary>
    /// Активен ли терминал в данный момент
    /// </summary>
    bool IsActive { get; }

    /// <summary>
    /// Событие завершения транзакции
    /// </summary>
    event EventHandler<PaymentTransaction>? TransactionCompleted;

    /// <summary>
    /// Событие изменения статуса терминала
    /// </summary>
    event EventHandler<TerminalStatusChangedEventArgs>? StatusChanged;

    /// <summary>
    /// Событие возникновения ошибки
    /// </summary>
    event EventHandler<TerminalErrorEventArgs>? ErrorOccurred;

    /// <summary>
    /// Событие изменения содержимого дисплея
    /// </summary>
    event EventHandler<TerminalDisplay>? DisplayChanged;

    /// <summary>
    /// Инициализировать терминал
    /// </summary>
    /// <returns>True, если инициализация прошла успешно</returns>
    Task<bool> InitializeAsync();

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
    /// Запустить операции терминала
    /// </summary>
    /// <returns>True, если терминал запустился успешно</returns>
    Task<bool> StartAsync();

    /// <summary>
    /// Остановить операции терминала
    /// </summary>
    /// <returns>Задача, представляющая операцию остановки</returns>
    Task StopAsync();

    /// <summary>
    /// Обработать платежную транзакцию
    /// </summary>
    /// <param name="amount">Сумма транзакции</param>
    /// <param name="currency">Код валюты</param>
    /// <param name="transactionType">Тип транзакции</param>
    /// <returns>Результат транзакции</returns>
    Task<PaymentTransaction> ProcessTransactionAsync(decimal amount, string currency = "RUB", TransactionType transactionType = TransactionType.Sale);

    /// <summary>
    /// Отменить текущую транзакцию
    /// </summary>
    /// <returns>True, если отмена прошла успешно</returns>
    Task<bool> CancelTransactionAsync();

    /// <summary>
    /// Отобразить текст на экране терминала
    /// </summary>
    /// <param name="display">Содержимое дисплея</param>
    /// <returns>True, если дисплей обновлен успешно</returns>
    Task<bool> DisplayAsync(TerminalDisplay display);

    /// <summary>
    /// Очистить дисплей терминала
    /// </summary>
    /// <returns>True, если дисплей очищен успешно</returns>
    Task<bool> ClearDisplayAsync();

    /// <summary>
    /// Получить статус терминала
    /// </summary>
    /// <returns>Информация о статусе терминала</returns>
    Task<Dictionary<string, object>> GetStatusAsync();

    /// <summary>
    /// Получить настройки терминала
    /// </summary>
    /// <returns>Словарь настроек терминала</returns>
    Task<Dictionary<string, object>> GetSettingsAsync();

    /// <summary>
    /// Установить настройку терминала
    /// </summary>
    /// <param name="key">Ключ настройки</param>
    /// <param name="value">Значение настройки</param>
    /// <returns>True, если настройка применена успешно</returns>
    Task<bool> SetSettingAsync(string key, object value);
}
