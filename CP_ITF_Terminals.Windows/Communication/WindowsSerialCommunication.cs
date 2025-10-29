using System.IO.Ports;
using System.Text;
using CP_ITF_Terminals.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace CP_ITF_Terminals.Windows.Communication;

/// <summary>
/// Реализация последовательной связи для Windows
/// </summary>
public class WindowsSerialCommunication : ISerialCommunication
{
    private readonly ILogger<WindowsSerialCommunication> _logger;
    private SerialPort? _serialPort;
    private bool _disposed;

    public bool IsOpen => _serialPort?.IsOpen ?? false;
    public string PortName { get; }
    public int BaudRate { get; }

    public event EventHandler<CP_ITF_Terminals.Core.Interfaces.SerialDataReceivedEventArgs>? DataReceived;
    public event EventHandler<SerialErrorEventArgs>? ErrorOccurred;

    public WindowsSerialCommunication(ILogger<WindowsSerialCommunication> logger, string portName, int baudRate = 9600)
    {
        _logger = logger;
        PortName = portName;
        BaudRate = baudRate;
    }

    public async Task<bool> OpenAsync()
    {
        try
        {
            if (_serialPort?.IsOpen == true)
            {
                _logger.LogWarning("Порт {PortName} уже открыт", PortName);
                return true;
            }

            _serialPort = new SerialPort(PortName, BaudRate)
            {
                DataBits = 8,
                Parity = Parity.None,
                StopBits = StopBits.One,
                Handshake = Handshake.None,
                ReadTimeout = 5000,
                WriteTimeout = 5000,
                Encoding = Encoding.UTF8
            };

            _serialPort.DataReceived += OnDataReceived;
            _serialPort.ErrorReceived += OnErrorReceived;

            _serialPort.Open();
            _logger.LogInformation("Порт {PortName} успешно открыт со скоростью {BaudRate}", PortName, BaudRate);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка открытия порта {PortName}", PortName);
            OnErrorOccurred(new SerialErrorEventArgs
            {
                ErrorCode = 1,
                ErrorMessage = $"Ошибка открытия порта: {ex.Message}",
                Exception = ex
            });
            return false;
        }
    }

    public async Task CloseAsync()
    {
        try
        {
            if (_serialPort?.IsOpen == true)
            {
                _serialPort.Close();
                _logger.LogInformation("Порт {PortName} закрыт", PortName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка закрытия порта {PortName}", PortName);
        }
    }

    public async Task<bool> SendAsync(byte[] data)
    {
        try
        {
            if (_serialPort?.IsOpen != true)
            {
                _logger.LogError("Порт {PortName} не открыт", PortName);
                return false;
            }

            _serialPort.Write(data, 0, data.Length);
            _logger.LogDebug("Отправлено {Length} байт в порт {PortName}", data.Length, PortName);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки данных в порт {PortName}", PortName);
            OnErrorOccurred(new SerialErrorEventArgs
            {
                ErrorCode = 2,
                ErrorMessage = $"Ошибка отправки данных: {ex.Message}",
                Exception = ex
            });
            return false;
        }
    }

    public async Task<bool> SendStringAsync(string data)
    {
        var bytes = Encoding.UTF8.GetBytes(data);
        return await SendAsync(bytes);
    }

    public async Task<int> ReadAsync(byte[] buffer, int offset, int count)
    {
        try
        {
            if (_serialPort?.IsOpen != true)
            {
                _logger.LogError("Порт {PortName} не открыт", PortName);
                return 0;
            }

            var bytesRead = _serialPort.Read(buffer, offset, count);
            _logger.LogDebug("Прочитано {BytesRead} байт из порта {PortName}", bytesRead, PortName);
            return bytesRead;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка чтения данных из порта {PortName}", PortName);
            OnErrorOccurred(new SerialErrorEventArgs
            {
                ErrorCode = 3,
                ErrorMessage = $"Ошибка чтения данных: {ex.Message}",
                Exception = ex
            });
            return 0;
        }
    }

    public async Task<string> ReadStringAsync()
    {
        try
        {
            if (_serialPort?.IsOpen != true)
            {
                _logger.LogError("Порт {PortName} не открыт", PortName);
                return string.Empty;
            }

            var data = _serialPort.ReadExisting();
            _logger.LogDebug("Прочитана строка из порта {PortName}: {Data}", PortName, data);
            return data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка чтения строки из порта {PortName}", PortName);
            OnErrorOccurred(new SerialErrorEventArgs
            {
                ErrorCode = 4,
                ErrorMessage = $"Ошибка чтения строки: {ex.Message}",
                Exception = ex
            });
            return string.Empty;
        }
    }

    public void ClearBuffers()
    {
        try
        {
            _serialPort?.DiscardInBuffer();
            _serialPort?.DiscardOutBuffer();
            _logger.LogDebug("Буферы порта {PortName} очищены", PortName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка очистки буферов порта {PortName}", PortName);
        }
    }

    private void OnDataReceived(object sender, System.IO.Ports.SerialDataReceivedEventArgs e)
    {
        try
        {
            var data = new byte[_serialPort!.BytesToRead];
            _serialPort.Read(data, 0, data.Length);
            
            var stringData = Encoding.UTF8.GetString(data);
            
            DataReceived?.Invoke(this, new CP_ITF_Terminals.Core.Interfaces.SerialDataReceivedEventArgs
            {
                Data = data,
                StringData = stringData
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка обработки полученных данных из порта {PortName}", PortName);
        }
    }

    private void OnErrorReceived(object sender, SerialErrorReceivedEventArgs e)
    {
        var errorMessage = e.EventType switch
        {
            SerialError.Frame => "Ошибка кадра",
            SerialError.Overrun => "Переполнение буфера",
            SerialError.RXOver => "Переполнение входного буфера",
            SerialError.RXParity => "Ошибка четности",
            SerialError.TXFull => "Переполнение выходного буфера",
            _ => "Неизвестная ошибка"
        };

        OnErrorOccurred(new SerialErrorEventArgs
        {
            ErrorCode = (int)e.EventType,
            ErrorMessage = errorMessage
        });
    }

    private void OnErrorOccurred(SerialErrorEventArgs e)
    {
        ErrorOccurred?.Invoke(this, e);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            try
            {
                if (_serialPort?.IsOpen == true)
                {
                    _serialPort.Close();
                }
                _serialPort?.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при освобождении ресурсов порта {PortName}", PortName);
            }
            finally
            {
                _disposed = true;
            }
        }
    }
}
