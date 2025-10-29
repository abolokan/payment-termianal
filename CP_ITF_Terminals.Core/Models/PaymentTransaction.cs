namespace CP_ITF_Terminals.Core.Models;

/// <summary>
/// Представляет платежную транзакцию
/// </summary>
public class PaymentTransaction
{
    /// <summary>
    /// Уникальный идентификатор транзакции
    /// </summary>
    public string TransactionId { get; set; } = string.Empty;

    /// <summary>
    /// Сумма транзакции
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Код валюты (например, "USD", "EUR", "RUB")
    /// </summary>
    public string Currency { get; set; } = "RUB";

    /// <summary>
    /// Тип транзакции
    /// </summary>
    public TransactionType Type { get; set; }

    /// <summary>
    /// Используемый способ оплаты
    /// </summary>
    public PaymentMethod Method { get; set; }

    /// <summary>
    /// Статус транзакции
    /// </summary>
    public TransactionStatus Status { get; set; }

    /// <summary>
    /// Временная метка транзакции
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Номер карты (замаскированный)
    /// </summary>
    public string? CardNumber { get; set; }

    /// <summary>
    /// Имя держателя карты
    /// </summary>
    public string? CardholderName { get; set; }

    /// <summary>
    /// Код авторизации
    /// </summary>
    public string? AuthCode { get; set; }

    /// <summary>
    /// Референсный номер
    /// </summary>
    public string? ReferenceNumber { get; set; }

    /// <summary>
    /// Дополнительные данные транзакции
    /// </summary>
    public Dictionary<string, object> AdditionalData { get; set; } = new();

    /// <summary>
    /// Сообщение об ошибке, если транзакция не удалась
    /// </summary>
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Типы транзакций
/// </summary>
public enum TransactionType
{
    /// <summary>
    /// Транзакция продажи
    /// </summary>
    Sale,

    /// <summary>
    /// Транзакция возврата
    /// </summary>
    Refund,

    /// <summary>
    /// Аннулирование транзакции
    /// </summary>
    Void,

    /// <summary>
    /// Предварительная авторизация
    /// </summary>
    PreAuth,

    /// <summary>
    /// Захват предварительно авторизованной суммы
    /// </summary>
    Capture,

    /// <summary>
    /// Транзакция отмены
    /// </summary>
    Reversal
}

/// <summary>
/// Способы оплаты
/// </summary>
public enum PaymentMethod
{
    /// <summary>
    /// Кредитная карта
    /// </summary>
    CreditCard,

    /// <summary>
    /// Дебетовая карта
    /// </summary>
    DebitCard,

    /// <summary>
    /// Бесконтактная оплата
    /// </summary>
    Contactless,

    /// <summary>
    /// Мобильная оплата
    /// </summary>
    Mobile,

    /// <summary>
    /// Наличные
    /// </summary>
    Cash,

    /// <summary>
    /// Другой способ оплаты
    /// </summary>
    Other
}

/// <summary>
/// Статус транзакции
/// </summary>
public enum TransactionStatus
{
    /// <summary>
    /// Транзакция инициирована
    /// </summary>
    Initiated,

    /// <summary>
    /// Транзакция в процессе
    /// </summary>
    InProgress,

    /// <summary>
    /// Транзакция одобрена
    /// </summary>
    Approved,

    /// <summary>
    /// Транзакция отклонена
    /// </summary>
    Declined,

    /// <summary>
    /// Транзакция отменена
    /// </summary>
    Cancelled,

    /// <summary>
    /// Транзакция не удалась
    /// </summary>
    Failed,

    /// <summary>
    /// Таймаут транзакции
    /// </summary>
    Timeout
}
