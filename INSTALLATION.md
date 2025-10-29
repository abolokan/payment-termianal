# Инструкция по установке и настройке

## Требования

- .NET 9.0 SDK или выше
- Visual Studio 2022 (рекомендуется) или VS Code
- Доступ к последовательному порту для подключения терминала

## Установка

### 1. Клонирование репозитория

```bash
git clone <repository-url>
cd CpItf/Terminals
```

### 2. Восстановление зависимостей

```bash
dotnet restore
```

### 3. Сборка решения

```bash
dotnet build
```

### 4. Запуск тестов

```bash
dotnet test
```

## Настройка терминала

### Linux

1. Подключите терминал к USB порту
2. Определите устройство:
   ```bash
   ls /dev/ttyUSB*
   # или
   ls /dev/ttyACM*
   ```

3. Убедитесь, что у пользователя есть права доступа к порту:
   ```bash
   sudo usermod -a -G dialout $USER
   # Перелогиньтесь после выполнения команды
   ```

4. В коде укажите правильный путь к порту:
   ```csharp
   var portName = "/dev/ttyUSB0"; // или другой доступный порт
   ```

### Windows

1. Подключите терминал к USB порту
2. Определите COM порт в Диспетчере устройств
3. В коде укажите правильный COM порт:
   ```csharp
   var portName = "COM1"; // или другой доступный порт
   ```

## Примеры использования

### Базовое использование

```csharp
using CP_ITF_Terminals.Core.Interfaces;
using CP_ITF_Terminals.Core.Models;

// Создание терминала (Linux)
var logger = // ваш ILogger
var serialCommunication = new LinuxSerialCommunication(logger, "/dev/ttyUSB0");
var terminal = new LinuxIngenicoTerminal(logger, serialCommunication, "/dev/ttyUSB0");

// Инициализация
await terminal.InitializeAsync();
await terminal.ConnectAsync();
await terminal.StartAsync();

// Обработка транзакции
var transaction = await terminal.ProcessTransactionAsync(100.50m, "RUB", TransactionType.Sale);
Console.WriteLine($"Транзакция: {transaction.Status}");

// Остановка
await terminal.StopAsync();
await terminal.DisconnectAsync();
```

### Использование с Dependency Injection

```csharp
var services = new ServiceCollection();
services.AddLogging(builder => builder.AddConsole());
services.AddSingleton<ITerminalManager, TerminalManager>();

var serviceProvider = services.BuildServiceProvider();
var terminalManager = serviceProvider.GetRequiredService<ITerminalManager>();

// Добавление терминала
var terminal = new LinuxIngenicoTerminal(logger, serialCommunication, "/dev/ttyUSB0");
terminalManager.AddTerminal(terminal);
```

## Конфигурация

### Настройки последовательного порта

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

## Устранение неполадок

### Проблемы с доступом к порту (Linux)

```bash
# Проверить права доступа
ls -l /dev/ttyUSB0

# Добавить пользователя в группу dialout
sudo usermod -a -G dialout $USER

# Перезагрузить правила udev
sudo udevadm control --reload-rules
sudo udevadm trigger
```

### Проблемы с COM портом (Windows)

1. Проверьте, что порт не используется другим приложением
2. Убедитесь, что драйверы терминала установлены
3. Попробуйте другой COM порт

### Проблемы с подключением

1. Проверьте правильность имени порта
2. Убедитесь, что терминал включен
3. Проверьте настройки последовательного порта (скорость, четность, стоп-биты)

## Логирование

Для включения подробного логирования:

```csharp
services.AddLogging(builder =>
{
    builder.AddConsole();
    builder.SetMinimumLevel(LogLevel.Debug);
});
```

## Поддержка

При возникновении проблем:

1. Проверьте логи приложения
2. Убедитесь, что все зависимости установлены
3. Проверьте настройки терминала
4. Создайте issue в репозитории с подробным описанием проблемы
