using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotAndGame.Server.UnitTests;

[TestClass]
public class GameStateTests
{
    private readonly GameState _state = new();

    [TestMethod]
    public void FirstPlayerGetsFirstColor()
    {
        var alex = _state.TryJoin("Alex")!;
        Assert.AreEqual("#E74C3C", alex.Color);
    }

    [TestMethod]
    public void ConcurrentPlayersHaveDifferentColorsEvenWithSameName()
    {
        var first = _state.TryJoin("Alex")!;
        var second = _state.TryJoin("Alex")!;
        Assert.AreNotEqual(first.Id, second.Id);
        Assert.AreNotEqual(first.Color, second.Color);
    }

    [TestMethod]
    public void PlayerColorIsStableAcrossMovesAndRosterChanges()
    {
        var alex = _state.TryJoin("Alex")!;
        var maria = _state.TryJoin("Maria")!;
        var before = _state.PlacePoint(maria.Id, 0, 1)!;
        _state.Leave(alex.Id);
        var after = _state.PlacePoint(maria.Id, 1, 0)!;

        Assert.AreEqual(maria.Color, before.Color);
        Assert.AreEqual(maria.Color, after.Color);
        Assert.AreEqual(maria.Color, _state.GetPlayers().Single().Color);
    }

    [TestMethod]
    public void PointBelongsToItsAuthor()
    {
        _state.TryJoin("Alex");
        var maria = _state.TryJoin("Maria")!;
        _state.PlacePoint(maria.Id, 0.25f, 0.4f);
        var point = _state.GetPoints().Single();

        Assert.AreEqual(maria.Id, point.PlayerId);
        Assert.AreEqual(maria.Color, point.Color);
        Assert.AreEqual(0.25f, point.X);
        Assert.AreEqual(0.4f, point.Y);
    }

    [TestMethod]
    public void LeavingRemovesPlayerButPreservesTheirPointAndColor()
    {
        var alex = _state.TryJoin("Alex")!;
        var maria = _state.TryJoin("Maria")!;
        var point = _state.PlacePoint(alex.Id, 0.1f, 0.2f);
        _state.Leave(alex.Id);

        Assert.AreEqual(maria, _state.GetPlayers().Single());
        Assert.AreEqual(point, _state.GetPoints().Single());
        Assert.IsNull(_state.PlacePoint(alex.Id, 0, 0));
    }

    [TestMethod]
    public void NewParticipantReceivesAllPointsWhileAnotherPlayerRemains()
    {
        var alex = _state.TryJoin("Alex")!;
        var maria = _state.TryJoin("Maria")!;
        _state.PlacePoint(alex.Id, 0, 0);
        _state.PlacePoint(maria.Id, 1, 1);
        var points = _state.GetPoints();
        _state.Leave(alex.Id);
        var ivan = _state.TryJoin("Ivan")!;
        _state.Leave(maria.Id);

        Assert.AreNotEqual(alex.Id, ivan.Id);
        Assert.AreEqual(2, points.Length);
        CollectionAssert.AreEqual(points, _state.GetPoints());
    }

    [TestMethod]
    public void LastPlayerLeavingClearsField()
    {
        var alex = _state.TryJoin("Alex")!;
        _state.PlacePoint(alex.Id, 0, 1);
        _state.Leave(alex.Id);

        Assert.AreEqual(0, _state.GetPlayers().Length);
        Assert.AreEqual(0, _state.GetPoints().Length);
    }

    [TestMethod]
    public void NextSessionStartsWithEmptyFieldAndFreshPalette()
    {
        var alex = _state.TryJoin("Alex")!;
        _state.PlacePoint(alex.Id, 0.1f, 0.2f);
        _state.Leave(alex.Id);
        var ivan = _state.TryJoin("Ivan")!;

        Assert.AreEqual(ivan, _state.GetPlayers().Single());
        Assert.AreEqual(alex.Color, ivan.Color);
        Assert.AreEqual(0, _state.GetPoints().Length);
    }

    [TestMethod]
    public void FullPaletteRejectsJoinUntilAColorIsAvailable()
    {
        for (int i = 0; i < 6; i++)
            Assert.IsNotNull(_state.TryJoin($"Player {i}"));

        var players = _state.GetPlayers();
        Assert.AreEqual(6, players.Select(p => p.Color).Distinct().Count());
        Assert.IsNull(_state.TryJoin("Extra"));
        _state.Leave(players[2].Id);
        Assert.AreEqual(players[2].Color, _state.TryJoin("Extra")!.Color);
    }

    [DataTestMethod]
    [DataRow(float.NaN, 0f)]
    [DataRow(0f, float.PositiveInfinity)]
    [DataRow(-0.1f, 0f)]
    [DataRow(0f, 1.1f)]
    public void InvalidCoordinatesAreIgnored(float x, float y)
    {
        var alex = _state.TryJoin("Alex")!;
        Assert.IsNull(_state.PlacePoint(alex.Id, x, y));
        Assert.AreEqual(0, _state.GetPoints().Length);
    }
}
