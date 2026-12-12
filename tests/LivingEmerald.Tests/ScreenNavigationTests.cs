using LivingEmerald.Game;
using LivingEmerald.Game.Screens;
using Microsoft.Xna.Framework.Input;
using Xunit;
using Pointer = System.Numerics.Vector2;

namespace LivingEmerald.Tests;

public sealed class ScreenNavigationTests
{
    [Fact]
    public void NormalStartHasOnlyMainMenuAndDiagnosticsAreExplicit()
    {
        var navigation = new ScreenNavigation(new());
        Assert.Empty(navigation.States); Assert.True(navigation.ApplyTransitions());
        Assert.Equal(GameScreen.MainMenu, navigation.Active);
        Assert.False(navigation.EscapeExits);
        Assert.False(GameOptions.Parse(["--width", "640", "--height", "360", "--scale", "2"]).DirectArena);
    }

    [Theory]
    [InlineData("--developer-lab")]
    [InlineData("--auto-demo")]
    [InlineData("--smoke-seconds", "2")]
    [InlineData("--capture", "capture.png")]
    [InlineData("--report", "report.json")]
    [InlineData("--vfx-review", "--capture", "capture.png")]
    [InlineData("--impact-review", "--capture", "capture.png")]
    [InlineData("--movement-review", "--capture", "capture.png")]
    [InlineData("--new-moves-review", "--capture", "capture.png")]
    [InlineData("--sprite-review", "--capture", "capture.png")]
    public void AllExistingDevelopmentModesKeepDirectEntryAndEscapeExit(params string[] args)
    {
        var navigation = new ScreenNavigation(GameOptions.Parse(args)); navigation.ApplyTransitions();
        Assert.Equal(GameScreen.Arena, navigation.Active); Assert.True(navigation.EscapeExits);
        Assert.False(navigation.Navigate(MenuAction.Back, new())); Assert.False(navigation.ApplyTransitions());
    }

    [Fact]
    public void DedicatedMenuReviewUsesNormalNavigationAndRejectsMixedDiagnostics()
    {
        Assert.False(GameOptions.Parse(["--menu-review", "--capture", "menu.png", "--report", "menu.json"]).DirectArena);
        Assert.Throws<ArgumentException>(() => GameOptions.Parse(["--menu-review"]));
        Assert.Throws<ArgumentException>(() => GameOptions.Parse(["--menu-review", "--capture", "menu.png", "--developer-lab"]));
    }

    [Fact]
    public void SettingsCoverWithoutExitingOrDestroyingMainAndPopResumesSameObject()
    {
        var events = new List<string>();
        var navigation = new ScreenNavigation(new(), screen => events.Add("enter " + screen), screen => events.Add("exit " + screen));
        navigation.ApplyTransitions(); var main = Assert.Single(navigation.States);
        navigation.Navigate(MenuAction.Settings, new());
        Assert.Same(main, Assert.Single(navigation.States)); // Request cannot mutate traversal.
        navigation.ApplyTransitions();
        Assert.Equal(new[] { "enter MainMenu", "enter Settings" }, events);
        Assert.Equal(2, navigation.DrawingStates.Count);
        Assert.Equal(GameScreen.Settings, Assert.Single(navigation.UpdatingStates).Screen);
        Assert.Equal(GameScreen.Settings, Assert.Single(navigation.InputStates).Screen);
        navigation.Navigate(MenuAction.Back, new()); navigation.ApplyTransitions();
        Assert.Same(main, Assert.Single(navigation.States));
        Assert.Equal(new[] { "enter MainMenu", "enter Settings", "exit Settings" }, events);
    }

    [Fact]
    public void PushPopReplaceAndClearHaveOrderedLifecyclesWithoutTouchingCoveredState()
    {
        var events = new List<string>();
        var navigation = new ScreenNavigation(new(), screen => events.Add("+" + screen), screen => events.Add("-" + screen));
        navigation.ApplyTransitions(); var main = navigation.States[0];
        navigation.Push(new(GameScreen.Settings)); navigation.ApplyTransitions();
        navigation.Replace(new(GameScreen.Arena)); navigation.ApplyTransitions();
        Assert.Same(main, navigation.States[0]);
        Assert.Equal(GameScreen.Arena, Assert.Single(navigation.DrawingStates).Screen);
        navigation.Clear(); Assert.Equal(2, navigation.States.Count); navigation.ApplyTransitions();
        Assert.Empty(navigation.States); Assert.Null(navigation.Active);
        Assert.Equal(new[] { "+MainMenu", "+Settings", "-Settings", "+Arena", "-Arena", "-MainMenu" }, events);
        navigation.Pop(); navigation.ApplyTransitions(); Assert.Empty(navigation.States);
    }

    [Fact]
    public void TransitionsRequestedByLifecycleCallbacksWaitUntilTheNextBoundary()
    {
        ScreenNavigation? navigation = null;
        navigation = new(new(), screen => { if (screen == GameScreen.Settings) navigation!.Pop(); });
        navigation.ApplyTransitions(); navigation.Push(new(GameScreen.Settings)); navigation.ApplyTransitions();
        Assert.Equal(GameScreen.Settings, navigation.Active);
        navigation.ApplyTransitions(); Assert.Equal(GameScreen.MainMenu, navigation.Active);
        navigation.Shutdown(); Assert.Empty(navigation.States);
    }

    [Fact]
    public void StartingClearsMenuAndBackEndsArenaRatherThanRetainingASession()
    {
        int starts = 0, ends = 0;
        var navigation = new ScreenNavigation(new(), screen => { if (screen == GameScreen.Arena) starts++; },
            screen => { if (screen == GameScreen.Arena) ends++; });
        navigation.ApplyTransitions(); var oldMenu = navigation.States[0];
        Assert.False(navigation.Navigate(MenuAction.Back, new()));
        navigation.Navigate(MenuAction.Start, new()); navigation.ApplyTransitions();
        navigation.Navigate(MenuAction.Confirm, new()); navigation.ApplyTransitions();
        Assert.Single(navigation.States); Assert.Equal(1, starts);
        Assert.False(navigation.Navigate(MenuAction.Settings, new())); // Not a pause implementation.
        navigation.Navigate(MenuAction.Back, new()); navigation.ApplyTransitions();
        Assert.NotSame(oldMenu, navigation.States[0]); Assert.Equal(1, ends);
        navigation.Navigate(MenuAction.Start, new()); navigation.ApplyTransitions();
        navigation.Navigate(MenuAction.Confirm, new()); navigation.ApplyTransitions(); Assert.Equal(2, starts);
        navigation.Shutdown(); Assert.Equal(2, ends);
    }

    [Fact]
    public void HeldActionsMovementAndTextAreBlockedUntilReleasedAcrossATransition()
    {
        var navigation = new ScreenNavigation(new()); navigation.ApplyTransitions();
        var keys = new KeyboardState(Keys.Enter, Keys.Down, Keys.D1, Keys.NumPad2, Keys.Space, Keys.W, Keys.Tab);
        navigation.Navigate(MenuAction.Start, keys); navigation.ApplyTransitions();
        foreach (var key in keys.GetPressedKeys()) Assert.True(navigation.Blocks(key));
        foreach (char key in new[] { '1', '2', ' ', 'w', '\t' }) Assert.True(navigation.Blocks(key));
        navigation.ReleaseKeys(keys); Assert.True(navigation.Blocks(Keys.D1));
        navigation.ReleaseKeys(new()); Assert.False(navigation.Blocks(Keys.D1)); Assert.False(navigation.Blocks('w'));
    }

    private static MenuAction Input(MainMenuScreen menu, GameScreen screen = GameScreen.MainMenu,
        Pointer? pointer = null, bool down = false, bool active = true, params Keys[] keys) =>
        menu.RouteInput(screen, 480,270, pointer ?? new(-100,-100), down ? ButtonState.Pressed : ButtonState.Released, keys.ToHashSet(), active);

    [Fact]
    public void KeyboardWrapsAndEnterConfirmsWhileEscapeOnlyReturnsFromSettings()
    {
        using var menu = new MainMenuScreen();
        Assert.Equal(MenuAction.None, Input(menu, keys:[Keys.Up])); Assert.Equal(2,menu.Selected);
        Assert.Equal(MenuAction.Quit, Input(menu, keys:[Keys.Enter]));
        Input(menu, keys:[Keys.Down]); Assert.Equal(0,menu.Selected);
        Assert.Equal(MenuAction.Start, Input(menu, keys:[Keys.Enter]));
        Input(menu, keys:[Keys.Down]); Assert.Equal(MenuAction.Settings, Input(menu, keys:[Keys.Enter]));
        Assert.Equal(MenuAction.None, Input(menu, keys:[Keys.Escape]));
        var settings = new SettingsScreen(); settings.Open(new(),[1,2,3],ButtonState.Released,new(-100,-100));
        Assert.Equal(MenuAction.Back, settings.RouteInput(new(-100,-100),ButtonState.Released,new HashSet<Keys>{Keys.Escape},true,_ => ""));
    }

    [Fact]
    public void MouseRequiresPressAndReleaseInsideTheSameButtonAndRejectsLetterbox()
    {
        using var menu = new MainMenuScreen();
        var box = MainMenuScreen.Button(480,270,1); var at = new Pointer(box.Center.X,box.Center.Y);
        Input(menu,pointer:at); Assert.Equal(1,menu.Hovered);
        Assert.Equal(MenuAction.None,Input(menu,pointer:at,down:true)); Assert.Equal(1,menu.Pressed);
        Assert.Equal(MenuAction.None,Input(menu,pointer:new(-20,135)));
        Input(menu,pointer:at,down:true); Assert.Equal(MenuAction.Settings,Input(menu,pointer:at));
        Input(menu,pointer:new(-20,135),down:true); Assert.Equal(MenuAction.None,Input(menu,pointer:at));
        Input(menu,pointer:at,down:true); Input(menu,pointer:at,down:true,active:false);
        Assert.Equal(MenuAction.None,Input(menu,pointer:at));
    }

    [Fact]
    public void CoveredMenuRetainsSelectionAndHeldMouseCannotActivateTheResumedPage()
    {
        using var menu = new MainMenuScreen(); Input(menu,keys:[Keys.Down]); Assert.Equal(1,menu.Selected);
        var pointer = new Pointer(240,185);
        menu.Focus(GameScreen.Settings,ButtonState.Pressed,pointer);
        Assert.Equal(MenuAction.None,Input(menu,GameScreen.Settings,pointer));
        menu.Focus(GameScreen.MainMenu,ButtonState.Pressed,pointer);
        Assert.Equal(1,menu.Selected);
        Assert.Equal(MenuAction.None,Input(menu,pointer:pointer)); Assert.Equal(1,menu.Selected);
    }
}
