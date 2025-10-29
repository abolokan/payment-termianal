using CP_ITF_Terminals.Core.Interfaces;
using CP_ITF_Terminals.Core.Models;
using CP_ITF_Terminals.Core.Services;
using CP_ITF_Terminals.Linux.Communication;
using CP_ITF_Terminals.Linux.Terminals;
using CP_ITF_Terminals.Windows.Communication;
using CP_ITF_Terminals.Windows.Terminals;
using CP_ITF_Terminals.Shared.Communication;
using CP_ITF_Terminals.Shared.Terminals;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CP_ITF_Terminals.Examples;

/// <summary>
/// Пример использования библиотеки для работы с терминалом Ingenico Self/4000
/// </summary>
class Program
{
    static async Task Main(string[] args)
    {
        // Настройка DI контейнера
        var services = new ServiceCollection();
        ConfigureServices(services);
        
        var serviceProvider = services.BuildServiceProvider();
        var logger = serviceProvider.GetRequiredService<ILogger<Program>>();

        try
        {
            logger.LogInformation("Запуск примера работы с терминалом Ingenico Self/4000");

            // Получить менеджер терминалов
            var terminalManager = serviceProvider.GetRequiredService<ITerminalManager>();

        // Определить тип подключения и создать соответствующий терминал
        var terminal = CreateTerminalForCurrentPlatform(serviceProvider, logger);
            
            if (terminal == null)
            {
                logger.LogError("Не удалось создать терминал для текущей платформы");
                return;
            }

            // Добавить терминал в менеджер
            terminalManager.AddTerminal(terminal);

            // Подписаться на события
            terminal.TransactionCompleted += OnTransactionCompleted;
            terminal.StatusChanged += OnStatusChanged;
            terminal.ErrorOccurred += OnErrorOccurred;
            terminal.DisplayChanged += OnDisplayChanged;

            // Инициализировать и подключить терминал
            logger.LogInformation("Инициализация терминала...");
            var initialized = await terminal.InitializeAsync();
            if (!initialized)
            {
                logger.LogError("Ошибка инициализации терминала");
                return;
            }

            logger.LogInformation("Подключение к терминалу...");
            var connected = await terminal.ConnectAsync();
            if (!connected)
            {
                logger.LogError("Ошибка подключения к терминалу");
                return;
            }

            // Запустить терминал
            logger.LogInformation("Запуск терминала...");
            var started = await terminal.StartAsync();
            if (!started)
            {
                logger.LogError("Ошибка запуска терминала");
                return;
            }

            // Показать приветственное сообщение
            await terminal.DisplayAsync(TerminalDisplay.CreateMessage("Добро пожаловать!", "Вставьте карту для оплаты"));

            // Обработать несколько транзакций
            await ProcessSampleTransactions(terminal, logger);

            // Остановить терминал
            logger.LogInformation("Остановка терминала...");
            await terminal.StopAsync();
            await terminal.DisconnectAsync();

            logger.LogInformation("Пример завершен успешно");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ошибка в примере");
        }
        finally
        {
            serviceProvider.Dispose();
        }
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Добавить логирование
        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        // Добавить менеджер терминалов
        services.AddSingleton<ITerminalManager, TerminalManager>();

        // Добавить фабрики для создания терминалов
        services.AddTransient<Func<string, ISerialCommunication>>(provider =>
        {
            var logger = provider.GetRequiredService<ILogger<ISerialCommunication>>();
            return portName =>
            {
                if (OperatingSystem.IsLinux())
                {
                    return new LinuxSerialCommunication(
                        provider.GetRequiredService<ILogger<LinuxSerialCommunication>>(), 
                        portName);
                }
                else if (OperatingSystem.IsWindows())
                {
                    return new WindowsSerialCommunication(
                        provider.GetRequiredService<ILogger<WindowsSerialCommunication>>(), 
                        portName);
                }
                else
                {
                    throw new NotSupportedException($"Платформа {Environment.OSVersion.Platform} не поддерживается");
                }
            };
        });
    }

    private static IPaymentTerminal? CreateTerminalForCurrentPlatform(IServiceProvider serviceProvider, ILogger logger)
    {
        try
        {
            // Проверить, есть ли переменная окружения для выбора типа подключения
            var connectionType = Environment.GetEnvironmentVariable("TERMINAL_CONNECTION") ?? "network";
            
            if (connectionType.ToLower() == "network")
            {
                // Создать сетевой терминал
                var host = Environment.GetEnvironmentVariable("TERMINAL_HOST") ?? "127.0.0.1";
                var port = int.Parse(Environment.GetEnvironmentVariable("TERMINAL_PORT") ?? "27015");
                
                logger.LogInformation("Используется сетевое подключение: {Host}:{Port}", host, port);
                
                var networkCommunication = new TcpNetworkCommunication(
                    serviceProvider.GetRequiredService<ILogger<TcpNetworkCommunication>>(),
                    host, port);
                
                return new NetworkIngenicoTerminal(
                    serviceProvider.GetRequiredService<ILogger<NetworkIngenicoTerminal>>(),
                    networkCommunication,
                    host, port);
            }
            else
            {
                // Создать последовательный терминал
                string portName;
                if (OperatingSystem.IsLinux())
                {
                    portName = "/dev/ttyUSB0"; // или другой доступный порт
                    logger.LogInformation("Используется Linux, порт: {PortName}", portName);
                }
                else if (OperatingSystem.IsWindows())
                {
                    portName = "COM1"; // или другой доступный порт
                    logger.LogInformation("Используется Windows, порт: {PortName}", portName);
                }
                else
                {
                    logger.LogError("Неподдерживаемая платформа: {Platform}", Environment.OSVersion.Platform);
                    return null;
                }

                // Создать последовательную связь
                var serialCommunicationFactory = serviceProvider.GetRequiredService<Func<string, ISerialCommunication>>();
                var serialCommunication = serialCommunicationFactory(portName);

                // Создать терминал
                if (OperatingSystem.IsLinux())
                {
                    return new LinuxIngenicoTerminal(
                        serviceProvider.GetRequiredService<ILogger<LinuxIngenicoTerminal>>(),
                        serialCommunication,
                        portName);
                }
                else if (OperatingSystem.IsWindows())
                {
                    return new WindowsIngenicoTerminal(
                        serviceProvider.GetRequiredService<ILogger<WindowsIngenicoTerminal>>(),
                        serialCommunication,
                        portName);
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ошибка создания терминала");
            return null;
        }
    }

    private static async Task ProcessSampleTransactions(IPaymentTerminal terminal, ILogger logger)
    {
        // Транзакция продажи
        logger.LogInformation("Обработка транзакции продажи...");
        var saleTransaction = await terminal.ProcessTransactionAsync(100.50m, "RUB", TransactionType.Sale);
        logger.LogInformation("Результат транзакции продажи: {Status}, ID: {TransactionId}", 
            saleTransaction.Status, saleTransaction.TransactionId);

        await Task.Delay(2000);

        // Транзакция возврата
        logger.LogInformation("Обработка транзакции возврата...");
        var refundTransaction = await terminal.ProcessTransactionAsync(50.25m, "RUB", TransactionType.Refund);
        logger.LogInformation("Результат транзакции возврата: {Status}, ID: {TransactionId}", 
            refundTransaction.Status, refundTransaction.TransactionId);

        await Task.Delay(2000);

        // Показать сообщение об успехе
        await terminal.DisplayAsync(TerminalDisplay.CreateSuccess("Все транзакции обработаны успешно!"));
    }

    private static void OnTransactionCompleted(object? sender, PaymentTransaction transaction)
    {
        Console.WriteLine($"Транзакция завершена: {transaction.TransactionId}, Статус: {transaction.Status}, Сумма: {transaction.Amount} {transaction.Currency}");
    }

    private static void OnStatusChanged(object? sender, TerminalStatusChangedEventArgs e)
    {
        Console.WriteLine($"Статус терминала изменен: {e.PreviousStatus} -> {e.NewStatus}");
    }

    private static void OnErrorOccurred(object? sender, TerminalErrorEventArgs e)
    {
        Console.WriteLine($"Ошибка терминала: {e.ErrorMessage}");
    }

    private static void OnDisplayChanged(object? sender, TerminalDisplay display)
    {
        Console.WriteLine($"Дисплей терминала: {display.Message}");
    }
}
