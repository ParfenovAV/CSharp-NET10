using MazeConsole.MazeModels;
using MazeConsole.MazeModels.Cells;
using MazeConsole.MazeModels.Intefaces;
using Moq;
using NUnit.Framework;

namespace MazeConsole.Tests.MazeModels.Cells;

public class PaidDoorTest
{
    // Проверяем, что если у игрока хватает монет, дверь открывается и метод возвращает true
    [Test]
    public void PlayerStepInMe_CanOpenDoor_WhenPlayerHasEnoughCoins()
    {
        // Preparation
        var playerMock = new Mock<IPlayer>();
        playerMock.SetupAllProperties();
        var player = playerMock.Object;
        player.Coin = 2; // монет ровно столько, сколько стоит дверь

        var mazeMock = new Mock<IMaze>();
        mazeMock.Setup(maze => maze.LogMessages)
            .Returns(new List<string>());

        var maze = mazeMock.Object;

        var paidDoor = new PaidDoor();
        paidDoor.MazeWhereIWasCreated = maze;

        // Act
        var result = paidDoor.PlayerStepInMe(player);

        // Assert
        Assert.IsTrue(result, "Player with enough coins should be able to open the door");
    }

    // Проверяем, что при нехватке монет в лог добавляется предупреждение для игрока
    [Test]
    public void PlayerStepInMe_AddsWarningLog_WhenPlayerDoesNotHaveEnoughCoins()
    {
        // Preparation
        var playerMock = new Mock<IPlayer>();
        playerMock.SetupAllProperties();
        var player = playerMock.Object;
        player.Coin = 0;

        var logMessages = new List<string>();
        // список создан отдельной переменной
        var mazeMock = new Mock<IMaze>();
        mazeMock.Setup(maze => maze.LogMessages)
            .Returns(logMessages);

        var maze = mazeMock.Object;

        var paidDoor = new PaidDoor();
        paidDoor.MazeWhereIWasCreated = maze;

        // Act
        Assert.Throws<Exception>(() => paidDoor.PlayerStepInMe(player));

        // Assert
        Assert.IsTrue(logMessages.Contains("You need 2 coins to open this door"),
            "We expect a warning message to be logged when player can't afford the door");
    }


    // Проверяем, что при успешном открытии дверь заменяется на землю
    [Test]
    public void PlayerStepInMe_ReplaceCellToGround_WhenDoorIsOpened()
    {
        // Preparation
        var playerMock = new Mock<IPlayer>();
        playerMock.SetupAllProperties();
        var player = playerMock.Object;
        player.Coin = 5; // монет с запасом, дверь точно должна открыться

        var mazeMock = new Mock<IMaze>();
        mazeMock.Setup(maze => maze.LogMessages)
            .Returns(new List<string>());

        var maze = mazeMock.Object;

        var paidDoor = new PaidDoor();
        paidDoor.MazeWhereIWasCreated = maze;

        // Act
        paidDoor.PlayerStepInMe(player);
        // тут исключения не будет, поэтому try-catch не нужен

        // Assert
        mazeMock.Verify(x => x.ReplaceCellToGround(paidDoor),
            Times.Once,
            "We think that door cell must be replaced with ground once opened");
    }

    
    // Проверяем, что монеты списываются ровно на цену двери, сразу на нескольких примерах
    [Test]
    [TestCase(2, 0)]     // было 2 монеты - осталось 0
    [TestCase(5, 3)]     // было 5 монет - осталось 3
    [TestCase(100, 98)]  // было 100 монет - осталось 98
    public void PlayerStepInMe_CoinIsDecreasingByDoorPrice_WhenDoorIsOpened(int coinBefore, int coinAfter)
    {
        // Preparation
        var paidDoor = new PaidDoor();

        var playerMock = new Mock<IPlayer>();
        playerMock.SetupProperty(x => x.Coin);
        // настраиваем "запоминание" только для свойства Coin, остальные свойства не нужны

        var player = playerMock.Object;
        player.Coin = coinBefore;

        var mazeMock = new Mock<IMaze>();
        mazeMock.Setup(maze => maze.LogMessages)
            .Returns(new List<string>());
        paidDoor.MazeWhereIWasCreated = mazeMock.Object;

        // Act
        paidDoor.PlayerStepInMe(player);

        // Assert
        Assert.IsTrue(player.Coin == coinAfter,
            $"Expected coin balance to be {coinAfter} after paying for the door, but was {player.Coin}");
    }

    // Проверяем, что дверь не пускает игрока, когда монет не хватает.
    // Отдельно берём граничный случай - на одну монету меньше цены
    [Test]
    [TestCase(0)]   // совсем без монет
    [TestCase(1)]   // на одну монету меньше цены двери
    [TestCase(-5)]  // отрицательный баланс
    public void PlayerStepInMe_ThrowsException_WhenPlayerCannotAffordDoor(int coinBefore)
    {
        // Preparation
        var playerMock = new Mock<IPlayer>();
        playerMock.SetupAllProperties();
        var player = playerMock.Object;
        player.Coin = coinBefore;

        var mazeMock = new Mock<IMaze>();
        mazeMock.Setup(maze => maze.LogMessages)
            .Returns(new List<string>());

        var paidDoor = new PaidDoor();
        paidDoor.MazeWhereIWasCreated = mazeMock.Object;

        // Act
        // Assert
        Assert.Throws<Exception>(() => paidDoor.PlayerStepInMe(player),
            $"Door costs {PaidDoor.DOOR_PRICE} coins, so player with {coinBefore} coins must not pass");
    }

    // Проверяем, что неудачная попытка не списывает монеты - баланс должен остаться прежним
    [Test]
    [TestCase(0)]
    [TestCase(1)]
    public void PlayerStepInMe_DoesNotTakeCoins_WhenPlayerCannotAffordDoor(int coinBefore)
    {
        // Preparation
        var playerMock = new Mock<IPlayer>();
        playerMock.SetupProperty(x => x.Coin);
        var player = playerMock.Object;
        player.Coin = coinBefore;

        var mazeMock = new Mock<IMaze>();
        mazeMock.Setup(maze => maze.LogMessages)
            .Returns(new List<string>());

        var paidDoor = new PaidDoor();
        paidDoor.MazeWhereIWasCreated = mazeMock.Object;

        // Act
        Assert.Throws<Exception>(() => paidDoor.PlayerStepInMe(player));

        // Assert
        Assert.IsTrue(player.Coin == coinBefore,
            $"Failed attempt must not change the balance, expected {coinBefore} but was {player.Coin}");
    }

    // Проверяем, что при нехватке монет дверь остаётся на карте и НЕ превращается в землю
    [Test]
    public void PlayerStepInMe_DoesNotReplaceCellToGround_WhenPlayerCannotAffordDoor()
    {
        // Preparation
        var playerMock = new Mock<IPlayer>();
        playerMock.SetupAllProperties();
        var player = playerMock.Object;
        player.Coin = 1; // на одну монету меньше цены

        var mazeMock = new Mock<IMaze>();
        mazeMock.Setup(maze => maze.LogMessages)
            .Returns(new List<string>());

        var paidDoor = new PaidDoor();
        paidDoor.MazeWhereIWasCreated = mazeMock.Object;

        // Act
        Assert.Throws<Exception>(() => paidDoor.PlayerStepInMe(player));

        // Assert
        mazeMock.Verify(x => x.ReplaceCellToGround(paidDoor),
            Times.Never,
            "Closed door must stay on the map when player cannot pay for it");
    }

    // Проверяем, что при успешном открытии в лог попадает сообщение об успехе
    [Test]
    public void PlayerStepInMe_AddsSuccessLog_WhenDoorIsOpened()
    {
        // Preparation
        var playerMock = new Mock<IPlayer>();
        playerMock.SetupAllProperties();
        var player = playerMock.Object;
        player.Coin = 2; // ровно цена двери

        var logMessages = new List<string>();
        var mazeMock = new Mock<IMaze>();
        mazeMock.Setup(maze => maze.LogMessages)
            .Returns(logMessages);

        var paidDoor = new PaidDoor();
        paidDoor.MazeWhereIWasCreated = mazeMock.Object;

        // Act
        paidDoor.PlayerStepInMe(player);

        // Assert
        Assert.IsTrue(logMessages.Contains("You opened the paid door"),
            "We expect a success message to be logged when the door is opened");
    }

    // Проверяем, что в тексте исключения есть данные для разбора проблемы:
    // где стоит дверь, сколько монет было у игрока и сид лабиринта для воспроизведения
    [Test]
    public void PlayerStepInMe_ExceptionMessageContainsDiagnostics_WhenPlayerCannotAffordDoor()
    {
        // Preparation
        var playerMock = new Mock<IPlayer>();
        playerMock.SetupAllProperties();
        var player = playerMock.Object;
        player.Coin = 1;

        var mazeMock = new Mock<IMaze>();
        mazeMock.Setup(maze => maze.LogMessages)
            .Returns(new List<string>());
        mazeMock.Setup(maze => maze.Seed)
            .Returns(12345);

        var paidDoor = new PaidDoor { X = 3, Y = 7 };
        paidDoor.MazeWhereIWasCreated = mazeMock.Object;

        // Act
        var exception = Assert.Throws<Exception>(() => paidDoor.PlayerStepInMe(player));

        // Assert
        Assert.That(exception.Message, Does.Contain("[3, 7]"),
            "Exception must tell where the door is");
        Assert.That(exception.Message, Does.Contain("Player coins: 1"),
            "Exception must tell how many coins the player had");
        Assert.That(exception.Message, Does.Contain("12345"),
            "Exception must contain maze seed to reproduce the case");
    }

    // Проверяем символ клетки - по нему дверь рисуется в консоли
    [Test]
    public void MySymbol_IsAlwaysD()
    {
        // Preparation
        var paidDoor = new PaidDoor();

        // Act
        var symbol = paidDoor.MySymbol;

        // Assert
        Assert.IsTrue(symbol == 'D',
            $"PaidDoor must be drawn as 'D' but was '{symbol}'");
    }

    // В PaidDoor текст предупреждения захардкожен ("You need 2 coins to open this door"),
    // а сама цена вынесена в константу DOOR_PRICE. Если цену поменяют, текст начнёт врать -
    // этот тест поймает расхождение
    [Test]
    public void DoorPrice_MatchesHardcodedWarningMessage()
    {
        // Assert
        Assert.IsTrue(PaidDoor.DOOR_PRICE == 2,
            $"Warning message says 2 coins, but DOOR_PRICE is {PaidDoor.DOOR_PRICE} - texts are out of sync");
    }
}