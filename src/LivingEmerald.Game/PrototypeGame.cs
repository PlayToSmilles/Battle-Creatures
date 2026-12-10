using System.Text.Json;
using LivingEmerald.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using NVector2 = System.Numerics.Vector2;
using LivingEmerald.Game.Diagnostics;
using LivingEmerald.Game.VisualEffects;

namespace LivingEmerald.Game;

internal sealed class PrototypeGame : Microsoft.Xna.Framework.Game
{
    private readonly GameOptions options;
    private readonly GraphicsDeviceManager graphics;
    private SpriteBatch batch = null!;
    private RenderTarget2D target = null!;
    private PixelCanvas canvas = null!;
    private SpriteSet mudkip = null!, squirtle = null!;
    private BattlefieldView field = null!;
    private BattleHud hud = null!;
    private CombatEffects effects = null!;
    private Battle battle = null!;
    private KeyboardState previousKeys;
    private readonly Queue<char> textCommands = new();
    private readonly Queue<Keys> keyCommands = new();
    private readonly HashSet<Keys> heldActionKeys = [];
    private readonly HashSet<string> observedInputs = [];
    private string exitReason = "window";
    private readonly HashSet<string> captures = [];
    private readonly List<object> trace = [];
    private readonly Dictionary<string, int> eventCounts = [];
    private readonly HashSet<int> orderedSlots = [];
    private int frame, resets;
    private float totalTime;
    private float playerTravel, enemyTravel;
    private float manualTravel, autonomousTravel;
    private int manualInputFrames, controlChanges;
    private int mouseAimFrames;
    private NVector2? mouseAimPoint;
    private readonly HashSet<string> controlModes = [];
    private string? pendingCapture;
    private VisualReview? visualReview;
    private ImpactFeedback feedback => effects.Feedback;
    private readonly RasterizerState worldRasterizer = new() { ScissorTestEnable = true, CullMode = CullMode.None };

    public PrototypeGame(GameOptions options)
    {
        this.options = options;
        graphics = new(this) { PreferredBackBufferWidth = options.Width * options.Scale, PreferredBackBufferHeight = options.Height * options.Scale, SynchronizeWithVerticalRetrace = true };
        Window.Title = "Pokemon Living Emerald - Combat Lab";
        Window.AllowUserResizing = true; IsMouseVisible = true;
        Window.TextInput += (_, e) =>
        {
            if (e.Key == Keys.Escape) keyCommands.Enqueue(Keys.Escape);
            // Normal Tab keydown is already buffered; ignore its text repeats while held.
            if (e.Character != '\t' || !heldActionKeys.Contains(Keys.Tab)) textCommands.Enqueue(char.ToLowerInvariant(e.Character));
        };
        Window.KeyDown += (_, e) => { if (heldActionKeys.Add(e.Key)) keyCommands.Enqueue(e.Key); };
        Window.KeyUp += (_, e) => heldActionKeys.Remove(e.Key);
        IsFixedTimeStep = true; TargetElapsedTime = TimeSpan.FromSeconds(1d / 60);
    }

    protected override void LoadContent()
    {
        batch = new(GraphicsDevice);
        target = new(GraphicsDevice, options.Width, options.Height, false, SurfaceFormat.Color, DepthFormat.None);
        canvas = new(GraphicsDevice, batch);
        string assets = Path.Combine(AppContext.BaseDirectory, "assets");
        mudkip = new(GraphicsDevice, Path.Combine(assets, "sprites", "0258"));
        squirtle = new(GraphicsDevice, Path.Combine(assets, "sprites", "0007"));
        float sceneHeight = options.Height - 152;
        var world = new WorldGeometry(new(24, 82, options.Width - 48, sceneHeight),
            new[] { new Box(78, 100, 18, 13), new Box(options.Width - 98, options.Height - 111, 20, 13) });
        battle = new(world, MoveData.Load(Path.Combine(assets, "moves.json")), mudkip.Clips, squirtle.Clips,
            new(options.Width * .34f, options.Height * .53f), new(options.Width * .66f, options.Height * .46f),
            initialControl: options.AutoDemo ? PlayerControlMode.Autonomous : PlayerControlMode.Manual);
        field = new(canvas, batch, options.Width, options.Height); hud = new(canvas, options.Width, options.Height); effects = new(canvas, mudkip, squirtle);
        if (options.VfxReview || options.ImpactReview || options.MovementReview)
            visualReview = new(options.Capture ?? throw new ArgumentException("Visual review requires --capture"), world,
                MoveData.Load(Path.Combine(assets, "moves.json")), mudkip.Clips, squirtle.Clips, options.ImpactReview, options.MovementReview);
        base.LoadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        // MonoGame issues an initial update with zero elapsed time before its first frame.
        if (dt <= 0) { base.Update(gameTime); return; }
        totalTime += dt; frame++;
        feedback.Update(dt);
        if (visualReview != null)
        {
            battle = visualReview.BeginFrame(battle, effects);
            if (visualReview.Finished) { exitReason = "vfx-review"; Exit(); return; }
        }
        var keys = Keyboard.GetState();
        var bufferedKeys = new HashSet<Keys>();
        while (keyCommands.TryDequeue(out var key)) bufferedKeys.Add(key);
        bool Pressed(Keys k) => bufferedKeys.Contains(k) || (keys.IsKeyDown(k) && previousKeys.IsKeyUp(k));
        var commands = new HashSet<char>();
        while (textCommands.TryDequeue(out char command)) commands.Add(command);
        foreach (var key in bufferedKeys) observedInputs.Add(key.ToString());
        foreach (char command in commands) observedInputs.Add("text:" + (int)command);
        if (Pressed(Keys.Escape) || commands.Contains((char)27)) { exitReason = "escape"; Exit(); }
        if (Pressed(Keys.R) || commands.Contains('r')) { battle.Reset(); effects.Clear(); resets++; }
        if (Pressed(Keys.Tab) || commands.Contains('\t')) battle.ToggleControl();
        bool Held(Keys k) => keys.IsKeyDown(k) || bufferedKeys.Contains(k);
        var movement = new NVector2(
            (Held(Keys.D) || Held(Keys.Right) || commands.Contains('d') ? 1 : 0) - (Held(Keys.A) || Held(Keys.Left) || commands.Contains('a') ? 1 : 0),
            (Held(Keys.S) || Held(Keys.Down) || commands.Contains('s') ? 1 : 0) - (Held(Keys.W) || Held(Keys.Up) || commands.Contains('w') ? 1 : 0));
        battle.SetManualMovement(movement);
        var mouse = Mouse.GetState();
        int viewScale = Math.Max(1, Math.Min(GraphicsDevice.Viewport.Width / options.Width, GraphicsDevice.Viewport.Height / options.Height));
        int viewX = (GraphicsDevice.Viewport.Width - options.Width * viewScale) / 2;
        int viewY = (GraphicsDevice.Viewport.Height - options.Height * viewScale) / 2;
        var screenMouse = visualReview?.Pointer is { } probe ? probe * viewScale + new NVector2(viewX, viewY) : new NVector2(mouse.X, mouse.Y);
        var pointer = new NVector2((screenMouse.X - viewX) / viewScale, (screenMouse.Y - viewY) / viewScale);
        mouseAimPoint = pointer.X >= 0 && pointer.X < options.Width && pointer.Y >= 40 && pointer.Y < options.Height - 70
            ? CombatViewport.ScreenToWorld(screenMouse, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height,
                options.Width, options.Height, feedback.Offset) : null;
        if (mouseAimPoint is { } point)
        {
            battle.SetManualAim(point - battle.Player.Position);
            if (battle.ControlMode == PlayerControlMode.Manual) mouseAimFrames++;
        }
        if (movement != NVector2.Zero && battle.ControlMode == PlayerControlMode.Manual) manualInputFrames++;
        var moveKeys = new[] { Keys.D1, Keys.D2, Keys.D3, Keys.D4 };
        for (int i = 0; i < 4; i++) if (Pressed(moveKeys[i]) || commands.Contains((char)('1' + i))) { if (battle.Order(i)) orderedSlots.Add(i); }
        previousKeys = keys;
        if (options.AutoDemo && !battle.Finished && battle.Player.Active == null && battle.Player.PendingSlot == null)
        {
            // Deterministic QA player: ordinary orders as soon as an action can be accepted.
            // No faster recovery, extra PP or altered attributes are granted.
            foreach (int slot in new[] { 0, 1, 2 })
            {
                if (battle.Order(slot)) { orderedSlots.Add(slot); break; }
            }
        }
        var pp = battle.Player.Position; var ep = battle.Enemy.Position;
        visualReview?.Drive(battle);
        battle.Update(dt);
        playerTravel += NVector2.Distance(pp, battle.Player.Position); enemyTravel += NVector2.Distance(ep, battle.Enemy.Position);
        if (battle.ControlMode == PlayerControlMode.Manual) manualTravel += NVector2.Distance(pp, battle.Player.Position);
        else autonomousTravel += NVector2.Distance(pp, battle.Player.Position);
        controlModes.Add(battle.ControlMode.ToString());
        mudkip.Update(battle.Player, battle.AdvancedTime); squirtle.Update(battle.Enemy, battle.AdvancedTime);
        effects.Update(dt, battle);
        foreach (var e in battle.Events)
        {
            effects.Add(e, battle);
            visualReview?.Observe(e, battle);
            eventCounts[e.Kind] = eventCounts.GetValueOrDefault(e.Kind) + 1;
            if (trace.Count < 1000) trace.Add(new { time = battle.Time, e.Kind, e.Text, x = e.Position.X, y = e.Position.Y,
                playerAimX = battle.Player.Aim.X, playerAimY = battle.Player.Aim.Y });
            if (e.Kind is "launch" or "hit" or "wave" or "finish") RequestCapture(e.Kind);
            if (e.Kind == "control") { controlChanges++; RequestCapture(e.Text); }
        }
        effects.FinishFrame(battle);
        visualReview?.Sample(battle, feedback, mudkip, squirtle, mouseAimPoint);
        battle.Events.Clear();
        if (frame == 60) RequestCapture("opening");
        if (options.SmokeSeconds > 0 && totalTime >= options.SmokeSeconds) { exitReason = "smoke"; RequestCapture("final"); Exit(); }
        base.Update(gameTime);
    }

    private void RequestCapture(string name)
    {
        if (visualReview == null && options.Capture != null && !captures.Contains(name)) pendingCapture = name;
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(target);
        // Base grass covers the one/two-pixel reveal at the scissored world edge during shake.
        GraphicsDevice.Clear(new Color(97, 153, 87));
        GraphicsDevice.ScissorRectangle = new(0, 40, options.Width, options.Height - 110);
        batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.NonPremultiplied,
            rasterizerState: worldRasterizer, transformMatrix: Matrix.CreateTranslation(feedback.Offset.X, feedback.Offset.Y, 0));
        field.Ground(battle); effects.DrawGround(); field.Entities(battle, mudkip, squirtle, effects.WorldDraws(battle), feedback.Flash);
        effects.DrawOverlays(); field.AimMarker(battle, mouseAimPoint);
        batch.End();
        GraphicsDevice.ScissorRectangle = new(0, 0, options.Width, options.Height);
        batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.NonPremultiplied);
        hud.Draw(battle, showResult: !effects.FreshDamage);
        batch.End();
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(new Color(10, 25, 31));
        int scale = Math.Max(1, Math.Min(GraphicsDevice.Viewport.Width / options.Width, GraphicsDevice.Viewport.Height / options.Height));
        var destination = new Rectangle((GraphicsDevice.Viewport.Width - options.Width * scale) / 2,
            (GraphicsDevice.Viewport.Height - options.Height * scale) / 2, options.Width * scale, options.Height * scale);
        batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.Opaque);
        batch.Draw(target, destination, Color.White); batch.End();
        visualReview?.Capture(target);
        if (pendingCapture is { } name && options.Capture is { } path)
        {
            string file = Path.Combine(Path.GetDirectoryName(path)!, Path.GetFileNameWithoutExtension(path) + "." + name + ".png");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            using var stream = File.Create(file); target.SaveAsPng(stream, options.Width, options.Height);
            captures.Add(name); pendingCapture = null;
        }
        base.Draw(gameTime);
    }

    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        visualReview?.Save();
        if (options.Report is { } path && battle != null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(new
            {
                backend = "MonoGame DesktopGL", sdk = Environment.Version.ToString(), frames = frame, elapsed = totalTime,
                battleFinished = battle.Finished, playerHP = battle.Player.HP, enemyHP = battle.Enemy.HP,
                battle.Hits, battle.Misses, playerTravel, enemyTravel, resets,
                manualTravel, autonomousTravel, manualInputFrames, mouseAimFrames, controlChanges, controlModes,
                observedInputs,
                controlMode = battle.ControlMode.ToString(), pendingControlMode = battle.PendingControlMode?.ToString(),
                playerX = battle.Player.Position.X, playerY = battle.Player.Position.Y,
                enemyNavigationRecoveries = battle.Enemy.NavigationRecoveries,
                visualBursts = effects.BurstCount, visualMarks = effects.MarkCount, peakVisualBursts = effects.PeakBursts, peakVisualMarks = effects.PeakMarks,
                playerPP = battle.Player.Moves.Select(x => x.PP), orderedSlots, eventCounts,
                mudkipAnimations = mudkip.ObservedAnimations, squirtleAnimations = squirtle.ObservedAnimations,
                mudkipDirections = mudkip.ObservedDirections, squirtleDirections = squirtle.ObservedDirections,
                captures, trace, cleanExit = true, exitReason
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        base.OnExiting(sender, args);
    }

    protected override void UnloadContent()
    { mudkip?.Dispose(); squirtle?.Dispose(); canvas?.Dispose(); target?.Dispose(); batch?.Dispose(); worldRasterizer.Dispose(); base.UnloadContent(); }
}
