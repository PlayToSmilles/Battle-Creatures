using LivingEmerald.Core;
using LivingEmerald.Game;
using LivingEmerald.Game.Screens;
using Microsoft.Xna.Framework.Input;
using Xunit;
using Pointer = System.Numerics.Vector2;
using Rectangle = Microsoft.Xna.Framework.Rectangle;

namespace LivingEmerald.Tests;

public sealed class CharacterSelectionTests
{
    private static Dictionary<string, MoveDefinition> Moves => MoveData.Load(Path.Combine(BattleSpecies.Assets, "moves.json"));
    private static CharacterSelectionScreen Screen(SpeciesCatalog? catalog = null)
    {
        var screen = new CharacterSelectionScreen(catalog ?? BattleSpecies.Catalog, Moves);
        screen.Focus(ButtonState.Released, new(-100, -100)); return screen;
    }
    private static MenuAction Input(CharacterSelectionScreen screen, params Keys[] keys) =>
        screen.RouteInput(new(-100,-100), ButtonState.Released, keys.ToHashSet(), true);
    private static MenuAction Mouse(CharacterSelectionScreen screen, Rectangle box, bool down, bool active = true) =>
        screen.RouteInput(new(box.Center.X, box.Center.Y), down ? ButtonState.Pressed : ButtonState.Released, new HashSet<Keys>(), active);

    [Fact]
    public void ListAndDetailsComeFromCanonicalCatalogAndAcceptAdditionalEntries()
    {
        var catalog = BattleSpecies.Catalog;
        var added = catalog.Species[0] with { Id = "extra", Name = "Extra", SecondaryElement = Element.Ground };
        var screen = Screen(catalog with { Species = [..catalog.Species, added] });
        Assert.Equal(5, screen.Species.Count); Assert.Equal(2, screen.PageCount);
        Input(screen, Keys.Up); Assert.Same(added, screen.Selected); Assert.Equal(1, screen.Page);
        Input(screen, Keys.Down); Assert.Equal(catalog.PlayerId, screen.Selected.Id); Assert.Equal(0, screen.Page);
        Mouse(screen, CharacterSelectionScreen.NextButton, true); Mouse(screen, CharacterSelectionScreen.NextButton, false);
        Assert.Same(added, screen.Selected);
        Mouse(screen, CharacterSelectionScreen.PreviousButton, true); Mouse(screen, CharacterSelectionScreen.PreviousButton, false);
        Assert.Equal(0, screen.Page);
    }

    [Theory]
    [InlineData("0258")]
    [InlineData("0007")]
    [InlineData("0252")]
    [InlineData("0255")]
    public void EachSpeciesConfirmsAndCreatesIndependentSessionsWithDefaultRival(string id)
    {
        var screen = Screen();
        while (screen.Selected.Id != id) Input(screen, Keys.Down);
        Assert.Equal(MenuAction.Confirm, Input(screen, Keys.Enter));
        var session = screen.SessionCatalog(screen.Selected.Id);
        Assert.Equal(id, session.PlayerId); Assert.Equal(BattleSpecies.Catalog.EnemyId, session.EnemyId);
        Assert.Equal("0258", BattleSpecies.Catalog.PlayerId);
        Battle Create() => new(new(new(0,0,1000,1000)), Moves, BattleSpecies.Participant(session.PlayerId),
            BattleSpecies.Participant(session.EnemyId), new(300,300), new(750,750));
        var old = Create(); old.Player.TakeDamage(15); old.Player.ApplyEffect(AttributeKind.Attack, -1, 5);
        old.SetManualAim(Pointer.UnitX); Assert.True(old.Order(1)); old.Update(Battle.FixedStepSeconds);
        var fresh = Create();
        Assert.Equal(id, fresh.Player.SpeciesId); Assert.Equal(session.EnemyId, fresh.Enemy.SpeciesId);
        Assert.Equal(screen.Selected.MaxHP, fresh.Player.HP); Assert.Empty(fresh.Player.Effects);
        Assert.Equal(screen.Selected.MoveIds.ToArray(), fresh.Player.Moves.Select(m => m.Definition.Id).ToArray());
        Assert.All(fresh.Player.Moves, move => { Assert.Equal(move.Definition.PP, move.PP); Assert.Equal(0,move.Cooldown); });
        Assert.NotSame(fresh.Player.Moves[0], fresh.Enemy.Moves[0]);
        Assert.Throws<InvalidDataException>(() => screen.SessionCatalog("missing"));
    }

    [Fact]
    public void MouseSelectsWithoutConfirmingAndRequiresAValidClickOnExplicitActions()
    {
        var screen = Screen();
        Assert.Equal(MenuAction.None, Mouse(screen, CharacterSelectionScreen.Row(2), true));
        Assert.Equal(MenuAction.None, Mouse(screen, CharacterSelectionScreen.Row(2), false));
        Assert.Equal("0252", screen.Selected.Id);
        Mouse(screen, CharacterSelectionScreen.ConfirmButton, true);
        Assert.Equal(MenuAction.None, Mouse(screen, CharacterSelectionScreen.BackButton, false));
        Mouse(screen, CharacterSelectionScreen.ConfirmButton, true);
        Assert.Equal(MenuAction.Confirm, Mouse(screen, CharacterSelectionScreen.ConfirmButton, false));
        Mouse(screen, CharacterSelectionScreen.BackButton, true);
        Assert.Equal(MenuAction.Back, Mouse(screen, CharacterSelectionScreen.BackButton, false));
        Assert.Equal(MenuAction.Back, Input(screen, Keys.Escape));
        Mouse(screen, CharacterSelectionScreen.ConfirmButton, true);
        Mouse(screen, CharacterSelectionScreen.ConfirmButton, true, false);
        Assert.Equal(MenuAction.None, Mouse(screen, CharacterSelectionScreen.ConfirmButton, false));
        screen.Focus(ButtonState.Pressed, new(300,240));
        Assert.Equal(MenuAction.None, Mouse(screen, CharacterSelectionScreen.ConfirmButton, false));
        screen.RouteInput(new(-20,240), ButtonState.Pressed, new HashSet<Keys>(), true);
        Assert.Equal(MenuAction.None, Mouse(screen, CharacterSelectionScreen.ConfirmButton, false));
    }

    [Fact]
    public void SelectionPushesAndCancelsWithoutDestroyingMenuAndConfirmClearsAtBoundary()
    {
        var navigation = new ScreenNavigation(new()); navigation.ApplyTransitions();
        var main = navigation.States[0]; using var menu = new MainMenuScreen();
        menu.Focus(GameScreen.CharacterSelection, ButtonState.Released, new(-100,-100));
        navigation.Navigate(MenuAction.Start, new(Keys.Enter));
        Assert.Same(main, Assert.Single(navigation.States)); navigation.ApplyTransitions();
        Assert.Same(main, navigation.States[0]); Assert.Equal(GameScreen.CharacterSelection, navigation.Active);
        Assert.Single(navigation.DrawingStates); Assert.True(navigation.Blocks(Keys.Enter));
        navigation.Navigate(MenuAction.Back, new(Keys.Escape)); navigation.ApplyTransitions();
        menu.Focus(GameScreen.MainMenu, ButtonState.Pressed, new(240,125));
        Assert.Same(main, Assert.Single(navigation.States)); Assert.Equal(0, menu.Selected);
        navigation.ReleaseKeys(new()); navigation.Navigate(MenuAction.Start, new()); navigation.ApplyTransitions();
        var held = new KeyboardState(Keys.Enter, Keys.D1, Keys.W, Keys.Space);
        navigation.Navigate(MenuAction.Confirm, held); Assert.Equal(2, navigation.States.Count);
        navigation.ApplyTransitions(); Assert.Equal(GameScreen.Arena, Assert.Single(navigation.States).Screen);
        foreach (var key in held.GetPressedKeys()) Assert.True(navigation.Blocks(key));
        navigation.ReleaseKeys(new()); Assert.False(navigation.Blocks(Keys.D1));
    }
}
