using Karpaty.Api.Controllers;
using Karpaty.Api.DBCommunication.Repositories.Interfaces;
using Karpaty.Api.Models;
using Karpaty.Api.Services;
using Karpaty.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Karpaty.Tests;

// =====================================
// RANDOM PLACE: SERVICE TESTS
// =====================================

public class RandomPlaceServiceTests
{
    private readonly Mock<IPlaceRepository> _repositoryMock;
    private readonly PlaceService _service;

    public RandomPlaceServiceTests()
    {
        _repositoryMock = new Mock<IPlaceRepository>();
        _service = new PlaceService(_repositoryMock.Object, NullLogger<PlaceService>.Instance);
    }

    [Fact]
    public async Task GetRandomPlaceAsync_ReturnsPlace_WhenDatabaseHasPlaces()
    {
        // Arrange
        var place = new Place { id = "1", name = "Водоспад Шипіт" };
        _repositoryMock.Setup(r => r.GetRandomAsync()).ReturnsAsync(place);

        // Act
        var result = await _service.GetRandomPlaceAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal("1", result!.id);
        Assert.Equal("Водоспад Шипіт", result.name);
    }

    [Fact]
    public async Task GetRandomPlaceAsync_ReturnsNull_WhenDatabaseIsEmpty()
    {
        // Arrange
        _repositoryMock.Setup(r => r.GetRandomAsync()).ReturnsAsync((Place?)null);

        // Act
        var result = await _service.GetRandomPlaceAsync();

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetRandomPlaceAsync_CallsRepositoryExactlyOnce()
    {
        // Arrange
        _repositoryMock.Setup(r => r.GetRandomAsync()).ReturnsAsync(new Place { id = "1" });

        // Act
        await _service.GetRandomPlaceAsync();

        // Assert
        _repositoryMock.Verify(r => r.GetRandomAsync(), Times.Once);
        _repositoryMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetRandomPlaceAsync_LogsWarning_WhenDatabaseIsEmpty()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<PlaceService>>();
        var service = new PlaceService(_repositoryMock.Object, loggerMock.Object);
        _repositoryMock.Setup(r => r.GetRandomAsync()).ReturnsAsync((Place?)null);

        // Act
        await service.GetRandomPlaceAsync();

        // Assert
        loggerMock.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task GetRandomPlaceAsync_DoesNotLogWarning_WhenPlaceFound()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<PlaceService>>();
        var service = new PlaceService(_repositoryMock.Object, loggerMock.Object);
        _repositoryMock.Setup(r => r.GetRandomAsync()).ReturnsAsync(new Place { id = "1" });

        // Act
        await service.GetRandomPlaceAsync();

        // Assert
        loggerMock.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never);
    }
}

// =====================================
// RANDOM PLACE: CONTROLLER TESTS
// =====================================

public class RandomPlaceControllerTests
{
    private readonly Mock<IPlaceService> _serviceMock;
    private readonly PlacesController _controller;

    public RandomPlaceControllerTests()
    {
        _serviceMock = new Mock<IPlaceService>();
        _controller = new PlacesController(_serviceMock.Object);
    }

    [Fact]
    public async Task GetRandom_Returns200WithPlace_WhenPlaceExists()
    {
        // Arrange
        var place = new Place { id = "1", name = "Говерла" };
        _serviceMock.Setup(s => s.GetRandomPlaceAsync()).ReturnsAsync(place);

        // Act
        var result = await _controller.GetRandom();

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(200, ok.StatusCode);
        var returned = Assert.IsType<Place>(ok.Value);
        Assert.Equal("1", returned.id);
        Assert.Equal("Говерла", returned.name);
    }

    [Fact]
    public async Task GetRandom_Returns404_WhenDatabaseIsEmpty()
    {
        // Arrange
        _serviceMock.Setup(s => s.GetRandomPlaceAsync()).ReturnsAsync((Place?)null);

        // Act
        var result = await _controller.GetRandom();

        // Assert
        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal(404, notFound.StatusCode);
    }

    [Fact]
    public async Task GetRandom_404Body_ContainsStatusAndMessage()
    {
        // Arrange
        _serviceMock.Setup(s => s.GetRandomPlaceAsync()).ReturnsAsync((Place?)null);

        // Act
        var result = await _controller.GetRandom();

        // Assert
        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        var body = notFound.Value!;
        var status = body.GetType().GetProperty("status")!.GetValue(body);
        var error = body.GetType().GetProperty("error")!.GetValue(body);

        Assert.Equal(404, status);
        Assert.Equal("У базі ще немає місць", error);
    }

    [Fact]
    public async Task GetRandom_CallsServiceExactlyOnce()
    {
        // Arrange
        _serviceMock.Setup(s => s.GetRandomPlaceAsync()).ReturnsAsync(new Place { id = "1" });

        // Act
        await _controller.GetRandom();

        // Assert
        _serviceMock.Verify(s => s.GetRandomPlaceAsync(), Times.Once);
    }
}
