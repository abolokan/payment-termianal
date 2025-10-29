using CP_ITF_Terminals.Core.Interfaces;
using CP_ITF_Terminals.Core.Models;
using CP_ITF_Terminals.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace CP_ITF_Terminals.Tests;

/// <summary>
/// Тесты для TerminalManager
/// </summary>
public class TerminalManagerTests
{
    private readonly Mock<ILogger<TerminalManager>> _mockLogger;
    private readonly Mock<IServiceProvider> _mockServiceProvider;
    private readonly TerminalManager _terminalManager;

    public TerminalManagerTests()
    {
        _mockLogger = new Mock<ILogger<TerminalManager>>();
        _mockServiceProvider = new Mock<IServiceProvider>();
        _terminalManager = new TerminalManager(_mockLogger.Object, _mockServiceProvider.Object);
    }

    [Fact]
    public void Constructor_ShouldInitializeCorrectly()
    {
        // Assert
        Assert.NotNull(_terminalManager);
        Assert.Empty(_terminalManager.Terminals);
        Assert.Empty(_terminalManager.TerminalInfos);
        Assert.Empty(_terminalManager.ConnectedTerminals);
        Assert.Empty(_terminalManager.ActiveTerminals);
    }

    [Fact]
    public void AddTerminal_WithValidTerminal_ShouldAddSuccessfully()
    {
        // Arrange
        var mockTerminal = CreateMockTerminal("test-terminal-1");

        // Act
        var result = _terminalManager.AddTerminal(mockTerminal.Object);

        // Assert
        Assert.True(result);
        Assert.Single(_terminalManager.Terminals);
        Assert.Contains(mockTerminal.Object, _terminalManager.Terminals);
    }

    [Fact]
    public void AddTerminal_WithNullTerminal_ShouldReturnFalse()
    {
        // Act
        var result = _terminalManager.AddTerminal(null!);

        // Assert
        Assert.False(result);
        Assert.Empty(_terminalManager.Terminals);
    }

    [Fact]
    public void AddTerminal_WithDuplicateId_ShouldReturnFalse()
    {
        // Arrange
        var mockTerminal1 = CreateMockTerminal("test-terminal-1");
        var mockTerminal2 = CreateMockTerminal("test-terminal-1");

        // Act
        var result1 = _terminalManager.AddTerminal(mockTerminal1.Object);
        var result2 = _terminalManager.AddTerminal(mockTerminal2.Object);

        // Assert
        Assert.True(result1);
        Assert.False(result2);
        Assert.Single(_terminalManager.Terminals);
    }

    [Fact]
    public void RemoveTerminal_WithValidId_ShouldRemoveSuccessfully()
    {
        // Arrange
        var mockTerminal = CreateMockTerminal("test-terminal-1");
        _terminalManager.AddTerminal(mockTerminal.Object);

        // Act
        var result = _terminalManager.RemoveTerminal("test-terminal-1");

        // Assert
        Assert.True(result);
        Assert.Empty(_terminalManager.Terminals);
    }

    [Fact]
    public void RemoveTerminal_WithInvalidId_ShouldReturnFalse()
    {
        // Act
        var result = _terminalManager.RemoveTerminal("non-existent-terminal");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void RemoveTerminal_WithEmptyId_ShouldReturnFalse()
    {
        // Act
        var result = _terminalManager.RemoveTerminal("");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void GetTerminal_WithValidId_ShouldReturnTerminal()
    {
        // Arrange
        var mockTerminal = CreateMockTerminal("test-terminal-1");
        _terminalManager.AddTerminal(mockTerminal.Object);

        // Act
        var result = _terminalManager.GetTerminal("test-terminal-1");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(mockTerminal.Object, result);
    }

    [Fact]
    public void GetTerminal_WithInvalidId_ShouldReturnNull()
    {
        // Act
        var result = _terminalManager.GetTerminal("non-existent-terminal");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task ProcessTransactionAsync_WithValidTerminal_ShouldProcessTransaction()
    {
        // Arrange
        var mockTerminal = CreateMockTerminal("test-terminal-1");
        var expectedTransaction = new PaymentTransaction
        {
            TransactionId = "test-txn-1",
            Amount = 100.50m,
            Currency = "RUB",
            Type = TransactionType.Sale,
            Status = TransactionStatus.Approved
        };

        mockTerminal.Setup(x => x.ProcessTransactionAsync(100.50m, "RUB", TransactionType.Sale))
                   .ReturnsAsync(expectedTransaction);

        _terminalManager.AddTerminal(mockTerminal.Object);

        // Act
        var result = await _terminalManager.ProcessTransactionAsync("test-terminal-1", 100.50m, "RUB", TransactionType.Sale);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expectedTransaction.TransactionId, result.TransactionId);
        Assert.Equal(expectedTransaction.Amount, result.Amount);
        Assert.Equal(expectedTransaction.Status, result.Status);
    }

    [Fact]
    public async Task ProcessTransactionAsync_WithInvalidTerminal_ShouldReturnFailedTransaction()
    {
        // Act
        var result = await _terminalManager.ProcessTransactionAsync("non-existent-terminal", 100.50m, "RUB", TransactionType.Sale);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(TransactionStatus.Failed, result.Status);
        Assert.Equal("Терминал не найден", result.ErrorMessage);
    }

    [Fact]
    public async Task CancelTransactionAsync_WithValidTerminal_ShouldCancelTransaction()
    {
        // Arrange
        var mockTerminal = CreateMockTerminal("test-terminal-1");
        mockTerminal.Setup(x => x.CancelTransactionAsync()).ReturnsAsync(true);

        _terminalManager.AddTerminal(mockTerminal.Object);

        // Act
        var result = await _terminalManager.CancelTransactionAsync("test-terminal-1");

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task CancelTransactionAsync_WithInvalidTerminal_ShouldReturnFalse()
    {
        // Act
        var result = await _terminalManager.CancelTransactionAsync("non-existent-terminal");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Dispose_ShouldDisposeAllTerminals()
    {
        // Arrange
        var mockTerminal1 = CreateMockTerminal("test-terminal-1");
        var mockTerminal2 = CreateMockTerminal("test-terminal-2");

        _terminalManager.AddTerminal(mockTerminal1.Object);
        _terminalManager.AddTerminal(mockTerminal2.Object);

        // Act
        _terminalManager.Dispose();

        // Assert
        mockTerminal1.Verify(x => x.Dispose(), Times.Once);
        mockTerminal2.Verify(x => x.Dispose(), Times.Once);
    }

    private Mock<IPaymentTerminal> CreateMockTerminal(string terminalId)
    {
        var mockTerminal = new Mock<IPaymentTerminal>();
        var terminalInfo = new TerminalInfo
        {
            Id = terminalId,
            Name = $"Test Terminal {terminalId}",
            Type = TerminalType.Ingenico,
            ConnectionString = "COM1",
            Model = "Self/4000",
            FirmwareVersion = "1.0.0"
        };

        mockTerminal.Setup(x => x.Info).Returns(terminalInfo);
        mockTerminal.Setup(x => x.IsConnected).Returns(false);
        mockTerminal.Setup(x => x.IsActive).Returns(false);

        return mockTerminal;
    }
}
