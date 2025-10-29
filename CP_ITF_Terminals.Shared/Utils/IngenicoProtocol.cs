using System.Text;

namespace CP_ITF_Terminals.Shared.Utils;

/// <summary>
/// Протокол для работы с терминалом Ingenico Self/4000
/// </summary>
public static class IngenicoProtocol
{
    /// <summary>
    /// Коды команд Ingenico
    /// </summary>
    public static class Commands
    {
        /// <summary>
        /// Инициализация терминала
        /// </summary>
        public const string INIT = "INIT";

        /// <summary>
        /// Статус терминала
        /// </summary>
        public const string STATUS = "STATUS";

        /// <summary>
        /// Начало транзакции
        /// </summary>
        public const string BEGIN_TRANSACTION = "BEGIN_TXN";

        /// <summary>
        /// Конец транзакции
        /// </summary>
        public const string END_TRANSACTION = "END_TXN";

        /// <summary>
        /// Дебетовая транзакция
        /// </summary>
        public const string DEBIT = "DEBIT";

        /// <summary>
        /// Кредитовая транзакция
        /// </summary>
        public const string CREDIT = "CREDIT";

        /// <summary>
        /// Отмена транзакции
        /// </summary>
        public const string CANCEL = "CANCEL";

        /// <summary>
        /// Отображение на экране
        /// </summary>
        public const string DISPLAY = "DISPLAY";

        /// <summary>
        /// Очистка экрана
        /// </summary>
        public const string CLEAR_DISPLAY = "CLEAR";

        /// <summary>
        /// Печать чека
        /// </summary>
        public const string PRINT = "PRINT";

        /// <summary>
        /// Получение строки с клавиатуры
        /// </summary>
        public const string GET_STRING = "GET_STRING";

        /// <summary>
        /// Получение подтверждения продажи
        /// </summary>
        public const string GET_CONFIRMATION = "GET_CONFIRM";
    }

    /// <summary>
    /// TCP команды для Ingenico Self/4000 (Network протокол)
    /// </summary>
    public static class TcpCommands
    {
        /// <summary>
        /// Отображение на экране (PosDisplay)
        /// </summary>
        public const char POS_DISPLAY = 'P';

        /// <summary>
        /// Получение клавиши (GetKey)
        /// </summary>
        public const char GET_KEY = 'K';

        /// <summary>
        /// Получение строки (GetString)
        /// </summary>
        public const char GET_STRING = 'S';

        /// <summary>
        /// Запрос безопасности (GetSecurity)
        /// </summary>
        public const char GET_SECURITY = 'T';

        /// <summary>
        /// Сообщение об ошибке (MessageBox)
        /// </summary>
        public const char MESSAGE_BOX = 'E';
    }

    /// <summary>
    /// Коды ответов Ingenico
    /// </summary>
    public static class Responses
    {
        /// <summary>
        /// Успешный ответ
        /// </summary>
        public const string OK = "OK";

        /// <summary>
        /// Ошибка
        /// </summary>
        public const string ERROR = "ERROR";

        /// <summary>
        /// Транзакция одобрена
        /// </summary>
        public const string APPROVED = "APPROVED";

        /// <summary>
        /// Транзакция отклонена
        /// </summary>
        public const string DECLINED = "DECLINED";

        /// <summary>
        /// Транзакция отменена
        /// </summary>
        public const string CANCELLED = "CANCELLED";

        /// <summary>
        /// Таймаут
        /// </summary>
        public const string TIMEOUT = "TIMEOUT";

        /// <summary>
        /// Карта вставлена
        /// </summary>
        public const string CARD_INSERTED = "CARD_INSERTED";

        /// <summary>
        /// Карта извлечена
        /// </summary>
        public const string CARD_REMOVED = "CARD_REMOVED";

        /// <summary>
        /// Ожидание карты
        /// </summary>
        public const string WAITING_CARD = "WAITING_CARD";
    }

    /// <summary>
    /// Коды ошибок Ingenico
    /// </summary>
    public static class ErrorCodes
    {
        /// <summary>
        /// Нет ошибки
        /// </summary>
        public const int NO_ERROR = 0;

        /// <summary>
        /// Ошибка связи
        /// </summary>
        public const int COMMUNICATION_ERROR = 1;

        /// <summary>
        /// Ошибка инициализации
        /// </summary>
        public const int INITIALIZATION_ERROR = 2;

        /// <summary>
        /// Ошибка транзакции
        /// </summary>
        public const int TRANSACTION_ERROR = 3;

        /// <summary>
        /// Ошибка карты
        /// </summary>
        public const int CARD_ERROR = 4;

        /// <summary>
        /// Таймаут
        /// </summary>
        public const int TIMEOUT_ERROR = 5;

        /// <summary>
        /// Ошибка отмены
        /// </summary>
        public const int CANCELLATION_ERROR = 6;

        /// <summary>
        /// Неизвестная ошибка
        /// </summary>
        public const int UNKNOWN_ERROR = 99;
    }

    /// <summary>
    /// Создать команду для отправки терминалу (Serial протокол)
    /// </summary>
    /// <param name="command">Команда</param>
    /// <param name="parameters">Параметры команды</param>
    /// <returns>Сформированная команда</returns>
    public static string CreateCommand(string command, params string[] parameters)
    {
        var commandBuilder = new StringBuilder();
        commandBuilder.Append(command);

        if (parameters.Length > 0)
        {
            commandBuilder.Append('|');
            commandBuilder.Append(string.Join("|", parameters));
        }

        commandBuilder.Append('\r');
        commandBuilder.Append('\n');

        return commandBuilder.ToString();
    }

    /// <summary>
    /// Создать TCP команду для отправки терминалу (Network протокол)
    /// </summary>
    /// <param name="type">Тип команды (P, K, S, T, E)</param>
    /// <param name="opt">Опция</param>
    /// <param name="display">Текст для отображения</param>
    /// <returns>Сформированная TCP команда</returns>
    public static string CreateTcpCommand(char type, short opt, string display = "")
    {
        // Заменить \n на | для TCP протокола
        var displayStr = display.Replace('\n', '|');
        return $"{type};{opt};{displayStr}\n";
    }

    /// <summary>
    /// Парсить ответ от терминала
    /// </summary>
    /// <param name="response">Ответ от терминала</param>
    /// <returns>Результат парсинга</returns>
    public static IngenicoResponse ParseResponse(string response)
    {
        if (string.IsNullOrWhiteSpace(response))
        {
            return new IngenicoResponse
            {
                Success = false,
                ErrorCode = ErrorCodes.COMMUNICATION_ERROR,
                ErrorMessage = "Пустой ответ от терминала"
            };
        }

        var parts = response.Trim().Split('|');
        var command = parts[0].Trim();

        var result = new IngenicoResponse
        {
            Command = command,
            Success = command == Responses.OK || command == Responses.APPROVED,
            ErrorCode = command == Responses.ERROR ? ErrorCodes.TRANSACTION_ERROR : ErrorCodes.NO_ERROR
        };

        if (parts.Length > 1)
        {
            result.Parameters = parts.Skip(1).ToArray();
        }

        if (!result.Success && parts.Length > 1)
        {
            result.ErrorMessage = parts[1];
        }

        return result;
    }

    /// <summary>
    /// Создать команду дебетовой транзакции
    /// </summary>
    /// <param name="amount">Сумма в копейках</param>
    /// <param name="currency">Код валюты</param>
    /// <param name="transactionId">Идентификатор транзакции</param>
    /// <returns>Команда дебетовой транзакции</returns>
    public static string CreateDebitCommand(decimal amount, string currency, string transactionId)
    {
        var amountInCents = (int)(amount * 100);
        return CreateCommand(Commands.DEBIT, 
            amountInCents.ToString("D12"), 
            GetCurrencyCode(currency), 
            transactionId);
    }

    /// <summary>
    /// Создать команду кредитовой транзакции
    /// </summary>
    /// <param name="amount">Сумма в копейках</param>
    /// <param name="currency">Код валюты</param>
    /// <param name="transactionId">Идентификатор транзакции</param>
    /// <returns>Команда кредитовой транзакции</returns>
    public static string CreateCreditCommand(decimal amount, string currency, string transactionId)
    {
        var amountInCents = (int)(amount * 100);
        return CreateCommand(Commands.CREDIT, 
            amountInCents.ToString("D12"), 
            GetCurrencyCode(currency), 
            transactionId);
    }

    /// <summary>
    /// Создать команду отмены транзакции
    /// </summary>
    /// <param name="transactionId">Идентификатор транзакции для отмены</param>
    /// <returns>Команда отмены транзакции</returns>
    public static string CreateCancelCommand(string transactionId)
    {
        return CreateCommand(Commands.CANCEL, transactionId);
    }

    /// <summary>
    /// Создать команду отображения на экране
    /// </summary>
    /// <param name="text">Текст для отображения</param>
    /// <param name="line">Номер строки</param>
    /// <returns>Команда отображения</returns>
    public static string CreateDisplayCommand(string text, int line = 0)
    {
        return CreateCommand(Commands.DISPLAY, line.ToString(), text);
    }

    /// <summary>
    /// Получить код валюты для Ingenico
    /// </summary>
    /// <param name="currency">Код валюты</param>
    /// <returns>Код валюты для Ingenico</returns>
    private static string GetCurrencyCode(string currency)
    {
        return currency.ToUpper() switch
        {
            "RUB" => "643",
            "USD" => "840",
            "EUR" => "978",
            "GBP" => "826",
            _ => "643" // По умолчанию рубли
        };
    }
}

/// <summary>
/// Ответ от терминала Ingenico
/// </summary>
public class IngenicoResponse
{
    /// <summary>
    /// Команда
    /// </summary>
    public string Command { get; set; } = string.Empty;

    /// <summary>
    /// Успешность выполнения
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Код ошибки
    /// </summary>
    public int ErrorCode { get; set; }

    /// <summary>
    /// Сообщение об ошибке
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Параметры ответа
    /// </summary>
    public string[] Parameters { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Временная метка ответа
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
