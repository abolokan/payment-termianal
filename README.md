# CP_ITF_Terminals

Библиотека для работы с платежными терминалами Ingenico Self/4000 на платформах Linux и Windows, написанная на .NET 9.

## Описание

Эта библиотека предоставляет кроссплатформенный интерфейс для работы с платежными терминалами Ingenico Self/4000. Она поддерживает как Linux, так и Windows платформы и обеспечивает единообразный API для управления терминалами.

## Возможности

- ✅ Кроссплатформенная поддержка (Linux и Windows)
- ✅ Асинхронная работа с терминалами
- ✅ Поддержка различных типов транзакций (продажа, возврат, отмена)
- ✅ Управление дисплеем терминала
- ✅ Обработка событий и ошибок
- ✅ Логирование и мониторинг
- ✅ Dependency Injection поддержка
- ✅ Unit тесты

## Структура проекта

```
CP_ITF_Terminals/
├── CP_ITF_Terminals.Core/           # Основные интерфейсы и модели
├── CP_ITF_Terminals.Linux/          # Linux-специфичная реализация
├── CP_ITF_Terminals.Windows/        # Windows-специфичная реализация
├── CP_ITF_Terminals.Shared/         # Общие утилиты и конфигурация
├── CP_ITF_Terminals.Tests/          # Unit тесты
├── Examples/                         # Примеры использования
└── CP_ITF_Terminals.sln            # Solution файл
```

## Установка

### Требования

- .NET 9.0 или выше
- Visual Studio 2022 или VS Code
- Доступ к последовательному порту (COM порт на Windows, /dev/tty* на Linux)

### Сборка

```bash
# Клонировать репозиторий
git clone <repository-url>
cd CP_ITF_Terminals

# Восстановить зависимости
dotnet restore

# Собрать решение
dotnet build

# Запустить тесты
dotnet test
```

## Использование

### Базовое использование

```csharp
using CP_ITF_Terminals.Core.Interfaces;
using CP_ITF_Terminals.Core.Models;
using CP_ITF_Terminals.Linux.Terminals; // или Windows
using CP_ITF_Terminals.Linux.Communication;

// Создание терминала
var logger = // ваш ILogger
var serialCommunication = new LinuxSerialCommunication(logger, "/dev/ttyUSB0");
var terminal = new LinuxIngenicoTerminal(logger, serialCommunication, "/dev/ttyUSB0");

// Инициализация и подключение
await terminal.InitializeAsync();
await terminal.ConnectAsync();
await terminal.StartAsync();

// Обработка транзакции
var transaction = await terminal.ProcessTransactionAsync(100.50m, "RUB", TransactionType.Sale);
Console.WriteLine($"Транзакция {transaction.TransactionId}: {transaction.Status}");

// Остановка
await terminal.StopAsync();
await terminal.DisconnectAsync();
```

### Использование с Dependency Injection

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var services = new ServiceCollection();

// Настройка сервисов
services.AddLogging(builder => builder.AddConsole());
services.AddSingleton<ITerminalManager, TerminalManager>();

// Регистрация фабрики терминалов
services.AddTransient<Func<string, IPaymentTerminal>>(provider =>
{
    var logger = provider.GetRequiredService<ILogger<IPaymentTerminal>>();
    return portName => new LinuxIngenicoTerminal(logger, portName);
});

var serviceProvider = services.BuildServiceProvider();
var terminalManager = serviceProvider.GetRequiredService<ITerminalManager>();

// Добавление терминала
var terminal = serviceProvider.GetRequiredService<Func<string, IPaymentTerminal>>()("/dev/ttyUSB0");
terminalManager.AddTerminal(terminal);
```

### Обработка событий

```csharp
// Подписка на события
terminal.TransactionCompleted += (sender, transaction) =>
{
    Console.WriteLine($"Транзакция завершена: {transaction.TransactionId}");
};

terminal.StatusChanged += (sender, e) =>
{
    Console.WriteLine($"Статус изменен: {e.PreviousStatus} -> {e.NewStatus}");
};

terminal.ErrorOccurred += (sender, e) =>
{
    Console.WriteLine($"Ошибка: {e.ErrorMessage}");
};

terminal.DisplayChanged += (sender, display) =>
{
    Console.WriteLine($"Дисплей: {display.Message}");
};
```

## Конфигурация

### Настройки терминала

```csharp
var configuration = new TerminalConfiguration
{
    PortName = "/dev/ttyUSB0",        // Linux: /dev/ttyUSB0, Windows: COM1
    BaudRate = 9600,                  // Скорость передачи
    DataBits = 8,                     // Биты данных
    Parity = ParityType.None,         // Четность
    StopBits = StopBitsType.One,      // Стоп-биты
    ReadTimeout = 5000,               // Таймаут чтения (мс)
    WriteTimeout = 5000,              // Таймаут записи (мс)
    TransactionTimeout = 120000,      // Таймаут транзакции (мс)
    EnableDebug = true                // Отладочный режим
};
```

## Поддерживаемые операции

### Типы транзакций

- `Sale` - Продажа
- `Refund` - Возврат
- `Void` - Аннулирование
- `PreAuth` - Предварительная авторизация
- `Capture` - Захват предварительно авторизованной суммы
- `Reversal` - Отмена транзакции

### Управление дисплеем

```csharp
// Простое сообщение
await terminal.DisplayAsync(TerminalDisplay.CreateText("Вставьте карту"));

// Сообщение с заголовком
await terminal.DisplayAsync(TerminalDisplay.CreateMessage("Ошибка", "Карта отклонена"));

// Сообщение об ошибке
await terminal.DisplayAsync(TerminalDisplay.CreateError("Ошибка связи с банком"));

// Сообщение об успехе
await terminal.DisplayAsync(TerminalDisplay.CreateSuccess("Оплата прошла успешно"));

// Очистка дисплея
await terminal.ClearDisplayAsync();
```

## Платформо-специфичные особенности

### Linux

- Использует `/dev/ttyUSB0`, `/dev/ttyACM0` и другие последовательные устройства
- Требует права доступа к последовательным портам
- Поддерживает RTS/CTS управление потоком

### Windows

- Использует COM порты (COM1, COM2, и т.д.)
- Автоматическое определение доступных портов
- Поддержка Windows-специфичных настроек последовательного порта

## Логирование

Библиотека использует стандартную систему логирования .NET:

```csharp
services.AddLogging(builder =>
{
    builder.AddConsole();
    builder.AddDebug();
    builder.SetMinimumLevel(LogLevel.Information);
});
```

Уровни логирования:
- `Debug` - Отладочная информация
- `Information` - Общая информация
- `Warning` - Предупреждения
- `Error` - Ошибки
- `Critical` - Критические ошибки

## Тестирование

```bash
# Запуск всех тестов
dotnet test

# Запуск тестов с покрытием
dotnet test --collect:"XPlat Code Coverage"

# Запуск конкретного теста
dotnet test --filter "TerminalManagerTests"
```

## Примеры

См. папку `Examples/` для полных примеров использования.

## Лицензия

[Укажите лицензию]

## Поддержка

Для вопросов и поддержки создайте issue в репозитории.

## Changelog

### v1.0.0
- Первоначальный релиз
- Поддержка Linux и Windows
- Базовые операции с терминалом Ingenico Self/4000
- Unit тесты
- Примеры использования
"# payment-termianal" 
