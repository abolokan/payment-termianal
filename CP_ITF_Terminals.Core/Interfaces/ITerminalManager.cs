using CP_ITF_Terminals.Core.Models;

namespace CP_ITF_Terminals.Core.Interfaces;

/// <summary>
/// Интерфейс для управления несколькими экземплярами платежных терминалов
/// </summary>
public interface ITerminalManager : IDisposable
{
    /// <summary>
    /// Все зарегистрированные терминалы
    /// </summary>
    IEnumerable<IPaymentTerminal> Terminals { get; }

    /// <summary>
    /// Информация о всех терминалах
    /// </summary>
    IEnumerable<TerminalInfo> TerminalInfos { get; }

    /// <summary>
    /// Подключенные терминалы
    /// </summary>
    IEnumerable<IPaymentTerminal> ConnectedTerminals { get; }

    /// <summary>
    /// Активные терминалы
    /// </summary>
    IEnumerable<IPaymentTerminal> ActiveTerminals { get; }

    /// <summary>
    /// Событие добавления терминала
    /// </summary>
    event EventHandler<TerminalInfo>? TerminalAdded;

    /// <summary>
    /// Событие удаления терминала
    /// </summary>
    event EventHandler<TerminalInfo>? TerminalRemoved;

    /// <summary>
    /// Событие изменения статуса терминала
    /// </summary>
    event EventHandler<TerminalStatusChangedEventArgs>? TerminalStatusChanged;

    /// <summary>
    /// Событие ошибки терминала
    /// </summary>
    event EventHandler<TerminalErrorEventArgs>? TerminalError;

    /// <summary>
    /// Добавить новый терминал
    /// </summary>
    /// <param name="terminal">Экземпляр терминала для добавления</param>
    /// <returns>True, если терминал добавлен успешно</returns>
    bool AddTerminal(IPaymentTerminal terminal);

    /// <summary>
    /// Удалить терминал
    /// </summary>
    /// <param name="terminalId">Идентификатор терминала</param>
    /// <returns>True, если терминал удален успешно</returns>
    bool RemoveTerminal(string terminalId);

    /// <summary>
    /// Получить терминал по идентификатору
    /// </summary>
    /// <param name="terminalId">Идентификатор терминала</param>
    /// <returns>Терминал или null, если не найден</returns>
    IPaymentTerminal? GetTerminal(string terminalId);

    /// <summary>
    /// Инициализировать все терминалы
    /// </summary>
    /// <returns>Задача, представляющая операцию инициализации</returns>
    Task InitializeAllAsync();

    /// <summary>
    /// Подключить все терминалы
    /// </summary>
    /// <returns>Задача, представляющая операцию подключения</returns>
    Task ConnectAllAsync();

    /// <summary>
    /// Отключить все терминалы
    /// </summary>
    /// <returns>Задача, представляющая операцию отключения</returns>
    Task DisconnectAllAsync();

    /// <summary>
    /// Запустить все терминалы
    /// </summary>
    /// <returns>Задача, представляющая операцию запуска</returns>
    Task StartAllAsync();

    /// <summary>
    /// Остановить все терминалы
    /// </summary>
    /// <returns>Задача, представляющая операцию остановки</returns>
    Task StopAllAsync();

    /// <summary>
    /// Обработать транзакцию на терминале
    /// </summary>
    /// <param name="terminalId">Идентификатор терминала</param>
    /// <param name="amount">Сумма транзакции</param>
    /// <param name="currency">Код валюты</param>
    /// <param name="transactionType">Тип транзакции</param>
    /// <returns>Результат транзакции</returns>
    Task<PaymentTransaction> ProcessTransactionAsync(string terminalId, decimal amount, string currency = "RUB", TransactionType transactionType = TransactionType.Sale);

    /// <summary>
    /// Отменить транзакцию на терминале
    /// </summary>
    /// <param name="terminalId">Идентификатор терминала</param>
    /// <returns>True, если отмена прошла успешно</returns>
    Task<bool> CancelTransactionAsync(string terminalId);
}
