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
    private readonly Dictionary<string, SpriteSet> sprites = [];
    private SpeciesCatalog originalSpecies = null!;
    private BattlefieldView field = null!;
    private BattleHud hud = null!;
    private CombatEffects effects = null!;
    private CombatAudio audio = null!;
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
    private DeveloperLabPanel? developerLab;
    private BattleDebugView? debugView;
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
            if (e.Character != '\t' || !heldActionKeys.Contains(Keys.Tab)) textCommands.Enqueue(e.Character);
        };
        Window.KeyDown += (_, e) => { if (heldActionKeys.Add(e.Key)) keyCommands.Enqueue(e.Key); };
        Window.KeyUp += (_, e) => heldActionKeys.Remove(e.Key);
        IsFixedTimeStep = true; TargetElapsedTime = TimeSpan.FromSeconds(1d / Battle.UpdatesPerSecond);
    }

    protected override void LoadContent()
    {
        batch = new(GraphicsDevice);
        target = new(GraphicsDevice, options.Width, options.Height, false, SurfaceFormat.Color, DepthFormat.None);
        canvas = new(GraphicsDevice, batch);
        string assets = Path.Combine(AppContext.BaseDirectory, "assets");
        audio = new(assets);
        float sceneHeight = options.Height - 152;
        var world = new WorldGeometry(new(24, 82, options.Width - 48, sceneHeight),
            new[] { new Box(78, 100, 18, 13), new Box(options.Width - 98, options.Height - 111, 20, 13) });
        var (moves, accuracy) = MoveData.LoadProfile(Path.Combine(assets, "moves.json"));
        originalSpecies = SpeciesData.Load(Path.Combine(assets, "species.json"), moves);
        foreach (var species in originalSpecies.Species)
            sprites.Add(species.Id, new(GraphicsDevice, SpeciesData.ResolveAsset(assets, species.SpriteDirectory),
                SpeciesData.ResolveAsset(assets, species.AnimationPath)));
        battle = NewBattle(world, moves, originalSpecies, accuracy);
        field = new(canvas, batch, options.Width, options.Height); hud = new(canvas, options.Width, options.Height); effects = new(canvas, sprites);
        if (options.DeveloperLab)
        {
            developerLab = new(moves, species: originalSpecies, accuracy: accuracy);
            debugView = new(canvas, options.Width, options.Height);
        }
        if (options.VfxReview || options.ImpactReview || options.MovementReview)
            visualReview = new(options.Capture ?? throw new ArgumentException("Visual review requires --capture"), world,
                moves, originalSpecies, sprites, options.ImpactReview, options.MovementReview, accuracy);
        base.LoadContent();
    }

    private Battle NewBattle(WorldGeometry world, Dictionary<string, MoveDefinition> moves, SpeciesCatalog catalog,
        ProjectileAccuracySettings accuracy)
    {
        foreach (var species in catalog.Species)
            foreach (var moveId in species.MoveIds)
                if (!sprites[species.Id].Supports(moves[moveId].Animation))
                    throw new InvalidDataException($"{species.Name}: animacao ausente para {moves[moveId].Name}.");

        var player = catalog.Species.First(species => species.Id == catalog.PlayerId);
        var enemy = catalog.Species.First(species => species.Id == catalog.EnemyId);
        var (playerStart, enemyStart) = StartingPositions();
        if (world.Blocked(playerStart, player.Radius) || world.Blocked(enemyStart, enemy.Radius) ||
            NVector2.Distance(playerStart, enemyStart) < player.Radius + enemy.Radius)
            throw new InvalidDataException("Os raios escolhidos nao cabem nas posicoes iniciais.");

        return new(world, moves, (player, sprites[player.Id].Clips), (enemy, sprites[enemy.Id].Clips), playerStart, enemyStart,
            initialControl: options.AutoDemo ? PlayerControlMode.Autonomous : PlayerControlMode.Manual, accuracy: accuracy);
    }

    private (NVector2 Left, NVector2 Right) StartingPositions() =>
        (new(options.Width * .34f, options.Height * .53f), new(options.Width * .66f, options.Height * .46f));

    private BattleSimulation NewSimulation(SimulationSettings settings, IReadOnlyDictionary<string, MoveDefinition> moves,
        SpeciesDefinition first, SpeciesDefinition second, ProjectileAccuracySettings accuracy)
    {
        var (left, right) = StartingPositions();
        var arena = new SimulationArena(battle.World.Bounds, battle.World.Obstacles, left.X, left.Y, right.X, right.Y);
        return new(settings, arena, moves, (first, sprites[first.Id].Clips), (second, sprites[second.Id].Clips), accuracy);
    }

    private void RestartBattle(Battle? replacement = null)
    {
        if (replacement == null) battle.Reset();
        else
        {
            battle = replacement;
            foreach (var sprite in sprites.Values) sprite.ResetPose();
            mouseAimPoint = null;
            pendingCapture = null;
        }
        effects.Clear();
        audio.Clear();
        resets++;
    }

    protected override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        // MonoGame issues an initial update with zero elapsed time before its first frame.
        if (dt <= 0) { base.Update(gameTime); return; }
        var keys = Keyboard.GetState();
        var bufferedKeys = new HashSet<Keys>();
        while (keyCommands.TryDequeue(out var key)) bufferedKeys.Add(key);
        bool Pressed(Keys k) => developerLab?.Blocks(k) != true &&
            (bufferedKeys.Contains(k) || (keys.IsKeyDown(k) && previousKeys.IsKeyUp(k)));
        if (IsActive)
        {
            if (Pressed(Keys.F2)) audio.Enabled = !audio.Enabled;
            if (Pressed(Keys.F3)) audio.Volume -= .1f;
            if (Pressed(Keys.F4)) audio.Volume += .1f;
        }
        var viewport = GraphicsDevice.Viewport;
        var view = CombatViewport.Fit(viewport.Width, viewport.Height, options.Width, options.Height);
        var mouse = Mouse.GetState();
        if (developerLab is { } lab)
        {
            lab.PollSimulation();
            foreach (var key in keys.GetPressedKeys())
                if (previousKeys.IsKeyUp(key)) bufferedKeys.Add(key);
            var visible = view.VisibleArea(viewport.Width, viewport.Height, options.Width, options.Height);
            var labPointer = view.ScreenToLogical(new(mouse.X, mouse.Y));
            var result = lab.RouteInput(visible, labPointer, mouse.LeftButton, keys, bufferedKeys, textCommands, IsActive);
            if (result != DeveloperLabPanel.InputResult.Pass)
            {
                audio.SetPaused(true);
                if (result == DeveloperLabPanel.InputResult.Apply &&
                    lab.Apply((moves, species, accuracy) => NewBattle(battle.World, moves, species ?? originalSpecies, accuracy)) is { } replacement)
                    RestartBattle(replacement);
                if (result == DeveloperLabPanel.InputResult.RunSimulation) lab.StartSimulation(NewSimulation);
                textCommands.Clear();
                heldActionKeys.RemoveWhere(keys.IsKeyUp);
                previousKeys = keys;
                base.Update(gameTime);
                return;
            }
        }
        audio.SetPaused(false);
        totalTime += dt; frame++;
        feedback.Update(dt);
        if (visualReview != null)
        {
            var previousBattle = battle;
            battle = visualReview.BeginFrame(battle, effects);
            if (!ReferenceEquals(previousBattle, battle)) audio.Clear();
            if (visualReview.Finished) { exitReason = "vfx-review"; Exit(); return; }
        }
        var commands = new HashSet<char>();
        while (textCommands.TryDequeue(out char command))
        {
            command = char.ToLowerInvariant(command);
            if (developerLab?.Blocks(command) != true) commands.Add(command);
        }
        foreach (var key in bufferedKeys) observedInputs.Add(key.ToString());
        foreach (char command in commands) observedInputs.Add("text:" + (int)command);
        if (Pressed(Keys.Escape) || commands.Contains((char)27)) { exitReason = "escape"; Exit(); }
        if (Pressed(Keys.R) || commands.Contains('r')) RestartBattle();
        if (Pressed(Keys.Tab) || commands.Contains('\t')) battle.ToggleControl();
        bool Held(Keys k) => developerLab?.Blocks(k) != true && (keys.IsKeyDown(k) || bufferedKeys.Contains(k));
        var movement = new NVector2(
            (Held(Keys.D) || Held(Keys.Right) || commands.Contains('d') ? 1 : 0) - (Held(Keys.A) || Held(Keys.Left) || commands.Contains('a') ? 1 : 0),
            (Held(Keys.S) || Held(Keys.Down) || commands.Contains('s') ? 1 : 0) - (Held(Keys.W) || Held(Keys.Up) || commands.Contains('w') ? 1 : 0));
        battle.SetManualMovement(movement);
        // Edge-triggered keydown/polling only: text repeats must never trigger a dodge.
        if (IsActive && Pressed(Keys.Space)) battle.TryManualDodge();
        var screenMouse = visualReview?.Pointer is { } probe ? probe * view.Scale + new NVector2(view.X, view.Y) : new NVector2(mouse.X, mouse.Y);
        var pointer = view.ScreenToLogical(screenMouse);
        mouseAimPoint = pointer.X >= 0 && pointer.X < options.Width && pointer.Y >= 40 && pointer.Y < options.Height - 70
            ? pointer - feedback.Offset : null;
        if (mouseAimPoint is { } point)
        {
            battle.SetManualAim(point - battle.Player.Position);
            if (battle.ControlMode == PlayerControlMode.Manual) mouseAimFrames++;
        }
        if (movement != NVector2.Zero && battle.ControlMode == PlayerControlMode.Manual) manualInputFrames++;
        var moveKeys = new[] { Keys.D1, Keys.D2, Keys.D3, Keys.D4 };
        for (int i = 0; i < 4; i++) if (Pressed(moveKeys[i]) || commands.Contains((char)('1' + i))) { if (battle.Order(i)) orderedSlots.Add(i); }
        developerLab?.ReleaseKeys(keys);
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
        var playerSprite = sprites[battle.Player.SpeciesId];
        var enemySprite = sprites[battle.Enemy.SpeciesId];
        playerSprite.Update(battle.Player, battle.AdvancedTime);
        enemySprite.Update(battle.Enemy, battle.AdvancedTime);
        effects.Update(dt, battle);
        audio.Consume(battle.Events);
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
        visualReview?.Sample(battle, feedback, playerSprite, enemySprite, mouseAimPoint);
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
        var viewport = GraphicsDevice.Viewport;
        var view = CombatViewport.Fit(viewport.Width, viewport.Height, options.Width, options.Height);
        var visible = view.VisibleArea(viewport.Width, viewport.Height, options.Width, options.Height);
        var layers = developerLab?.Layers ?? DebugLayer.None;
        int debugSlot = developerLab?.DebugSlot ?? 0;
        GraphicsDevice.SetRenderTarget(target);
        // Base grass covers the one/two-pixel reveal at the scissored world edge during shake.
        GraphicsDevice.Clear(new Color(97, 153, 87));
        GraphicsDevice.ScissorRectangle = new(0, 40, options.Width, options.Height - 110);
        batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.NonPremultiplied,
            rasterizerState: worldRasterizer, transformMatrix: Matrix.CreateTranslation(feedback.Offset.X, feedback.Offset.Y, 0));
        field.Ground(battle); effects.DrawGround(); field.Entities(battle, sprites, effects.WorldDraws(battle), feedback.Flash);
        effects.DrawOverlays();
        field.AimMarker(battle, developerLab?.IsOpen == true ? null : mouseAimPoint);
        if (layers != DebugLayer.None) debugView?.DrawWorld(battle, sprites, layers, debugSlot);
        batch.End();
        GraphicsDevice.ScissorRectangle = new(0, 0, options.Width, options.Height);
        batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.NonPremultiplied);
        hud.Draw(battle, showResult: !effects.FreshDamage, audioStatus: audio.Status);
        if (layers != DebugLayer.None) debugView?.DrawReadouts(battle, layers, debugSlot, visible);
        developerLab?.Draw(canvas, visible, (id, box) => sprites[id].DrawPreview(batch, box),
            battle.Player.Moves[debugSlot].Definition, audio.Status, battle);
        batch.End();
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(new Color(10, 25, 31));
        var destination = new Rectangle(view.X, view.Y, options.Width * view.Scale, options.Height * view.Scale);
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
            var defaultPlayer = sprites[originalSpecies.PlayerId];
            var defaultEnemy = sprites[originalSpecies.EnemyId];
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(new
            {
                backend = "MonoGame DesktopGL", sdk = Environment.Version.ToString(), frames = frame, elapsed = totalTime,
                audioRequested = audio.Requested, audioPlayed = audio.Played, audioDeviceAvailable = audio.DeviceAvailable,
                audioFailedAssets = audio.FailedAssets, audioEnabled = audio.Enabled, audioVolume = audio.Volume,
                battleFinished = battle.Finished, playerHP = battle.Player.HP, enemyHP = battle.Enemy.HP,
                battle.Hits, battle.Misses, playerTravel, enemyTravel, resets,
                manualTravel, autonomousTravel, manualInputFrames, mouseAimFrames, controlChanges, controlModes,
                observedInputs,
                controlMode = battle.ControlMode.ToString(), pendingControlMode = battle.PendingControlMode?.ToString(),
                playerX = battle.Player.Position.X, playerY = battle.Player.Position.Y,
                enemyNavigationRecoveries = battle.Enemy.NavigationRecoveries,
                visualBursts = effects.BurstCount, visualMarks = effects.MarkCount, peakVisualBursts = effects.PeakBursts, peakVisualMarks = effects.PeakMarks,
                playerPP = battle.Player.Moves.Select(x => x.PP), orderedSlots, eventCounts,
                playerSpecies = battle.Player.SpeciesId, enemySpecies = battle.Enemy.SpeciesId,
                mudkipAnimations = defaultPlayer.ObservedAnimations, squirtleAnimations = defaultEnemy.ObservedAnimations,
                mudkipDirections = defaultPlayer.ObservedDirections, squirtleDirections = defaultEnemy.ObservedDirections,
                captures, trace, cleanExit = true, exitReason
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        base.OnExiting(sender, args);
    }

    protected override void UnloadContent()
    { audio?.Dispose(); foreach (var sprite in sprites.Values) sprite.Dispose(); canvas?.Dispose(); target?.Dispose(); batch?.Dispose(); worldRasterizer.Dispose(); base.UnloadContent(); }
}
