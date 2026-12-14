using Microsoft.Xna.Framework.Input;

namespace LivingEmerald.Game.Screens;

internal enum GameScreen { MainMenu, CharacterSelection, Arena, Settings }
internal enum MenuAction { None, Start, Confirm, Settings, Back, Quit }

internal sealed record ScreenState(GameScreen Screen)
{
    public bool BlocksInputBelow => true;
    public bool BlocksUpdateBelow => true;
    public bool BlocksDrawBelow => Screen != GameScreen.Settings;
}

// Concrete application stack; requests are committed at a loop boundary, never during traversal.
internal sealed class ScreenNavigation
{
    private readonly HashSet<Keys> blocked = [];
    private readonly List<ScreenState> states = [];
    private readonly Queue<(Operation Kind, ScreenState? State)> pending = [];
    private readonly GameOptions options;
    private readonly Action<GameScreen>? enter, exit;
    private enum Operation { Push, Pop, Replace, Clear }
    public ScreenNavigation(GameOptions options, Action<GameScreen>? enter = null, Action<GameScreen>? exit = null)
    {
        this.options = options; this.enter = enter; this.exit = exit;
        Push(new(options.DirectArena ? GameScreen.Arena : GameScreen.MainMenu));
    }
    public GameScreen? Active => states.Count == 0 ? null : states[^1].Screen;
    public IReadOnlyList<ScreenState> States => states.AsReadOnly();
    public IReadOnlyList<ScreenState> InputStates => VisibleThrough(s => s.BlocksInputBelow);
    public IReadOnlyList<ScreenState> UpdatingStates => VisibleThrough(s => s.BlocksUpdateBelow);
    public IReadOnlyList<ScreenState> DrawingStates => VisibleThrough(s => s.BlocksDrawBelow);
    public bool EscapeExits => options.DirectArena;
    public void Push(ScreenState state) => pending.Enqueue((Operation.Push, state));
    public void Pop() => pending.Enqueue((Operation.Pop, null));
    public void Replace(ScreenState state) => pending.Enqueue((Operation.Replace, state));
    public void Clear() => pending.Enqueue((Operation.Clear, null));
    public bool ApplyTransitions()
    {
        int count = pending.Count;
        for (int i = 0; i < count; i++)
        {
            var request = pending.Dequeue();
            if (request.Kind == Operation.Clear) { while (states.Count > 0) RemoveTop(); }
            if (request.Kind is Operation.Pop or Operation.Replace) RemoveTop();
            if (request.Kind is Operation.Push or Operation.Replace)
            { states.Add(request.State!); enter?.Invoke(request.State!.Screen); }
        }
        return count > 0;
    }
    private void RemoveTop()
    {
        if (states.Count == 0) return;
        var removed = states[^1]; states.RemoveAt(states.Count - 1); exit?.Invoke(removed.Screen);
    }
    public void Shutdown()
    {
        pending.Clear();
        while (states.Count > 0) RemoveTop();
        pending.Clear();
    }
    private IReadOnlyList<ScreenState> VisibleThrough(Func<ScreenState, bool> blocks)
    {
        int first = states.Count - 1;
        while (first > 0 && !blocks(states[first])) first--;
        return first < 0 ? [] : states.GetRange(first, states.Count - first).AsReadOnly();
    }
    public bool Navigate(MenuAction action, KeyboardState keys)
    {
        switch (Active, action)
        {
            case (GameScreen.MainMenu, MenuAction.Start): Push(new(GameScreen.CharacterSelection)); break;
            case (GameScreen.CharacterSelection, MenuAction.Confirm): Clear(); Push(new(GameScreen.Arena)); break;
            case (GameScreen.CharacterSelection, MenuAction.Back): Pop(); break;
            case (GameScreen.MainMenu, MenuAction.Settings): Push(new(GameScreen.Settings)); break;
            case (GameScreen.Settings, MenuAction.Back) when !options.DirectArena: Pop(); break;
            case (GameScreen.Arena, MenuAction.Back) when !options.DirectArena: Replace(new(GameScreen.MainMenu)); break;
            default: return false;
        }
        blocked.UnionWith(keys.GetPressedKeys());
        return true;
    }
    public void ReleaseKeys(KeyboardState keys) => blocked.RemoveWhere(keys.IsKeyUp);
    public bool Blocks(Keys key) => blocked.Contains(key);
    public bool Blocks(char key) => key switch
    {
        >= 'a' and <= 'z' => Blocks((Keys)((int)Keys.A + key - 'a')),
        >= '0' and <= '9' => Blocks((Keys)((int)Keys.D0 + key - '0')) || Blocks((Keys)((int)Keys.NumPad0 + key - '0')),
        '\t' => Blocks(Keys.Tab), '\u001b' => Blocks(Keys.Escape), ' ' => Blocks(Keys.Space), _ => false
    };
}
