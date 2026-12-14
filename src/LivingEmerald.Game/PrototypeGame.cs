using System.Text.Json;
using LivingEmerald.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using NVector2 = System.Numerics.Vector2;
using LivingEmerald.Game.Diagnostics;
using LivingEmerald.Game.VisualEffects;
using LivingEmerald.Game.Screens;

namespace LivingEmerald.Game;

internal sealed class PrototypeGame : Microsoft.Xna.Framework.Game
{
    private readonly GameOptions options;
    private readonly GraphicsDeviceManager graphics;
    private readonly ScreenNavigation navigation;
    private MainMenuScreen? menu;
    private CharacterSelectionScreen? characterSelection;
    private SettingsScreen? settingsScreen;
    private readonly SettingsFile settingsFile;
    private PlayerSettings activeSettings;
    private int[] supportedScales;
    private readonly PlayerSettings startupSettings;
    private string settingsMessage = "";
    private SpeciesCatalog? sessionSpecies;
    private Dictionary<string, MoveDefinition> originalMoves = null!;
    private ProjectileAccuracySettings originalAccuracy = null!;
    private int menuFrames, arenaSessions;
    private double applicationTime;
    private readonly List<object> screenTrace = [];
    private readonly NavigationReview? navigationReview;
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
        settingsFile = new(options.MenuReview ? Path.GetDirectoryName(options.Capture!) : null,
            isolated: options.IsDiagnostic && !options.MenuReview);
        var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        supportedScales = PlayerSettings.AvailableScales(display.Width, display.Height, options.Width, options.Height);
        activeSettings = PlayerSettings.Startup(settingsFile.Load(), options, supportedScales);
        startupSettings = activeSettings;
        settingsMessage = settingsFile.Message;
        if (options.MenuReview) navigationReview = new();
        navigation = new(options, EnterScreen, ExitScreen);
        int initialScale = options.IsDiagnostic && !options.MenuReview ? options.Scale : activeSettings.WindowScale;
        graphics = new(this) { PreferredBackBufferWidth = options.Width * initialScale, PreferredBackBufferHeight = options.Height * initialScale, SynchronizeWithVerticalRetrace = true };
        Window.Title = options.DeveloperLab ? "Battle-Creatures - Developer Lab" : "Battle-Creatures";
        if (options.BalanceTrial != BalanceTrial.None)
            Window.Title += $" - Experimento {options.BalanceTrial}";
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
        if (options.SpriteReview)
        {
            SpriteResourceReview.Capture(GraphicsDevice, batch, canvas, assets, options.Capture!, options.Report);
            base.LoadContent();
            return;
        }
        audio = new(assets);
        SyncAudio();
        if ((!options.IsDiagnostic || options.MenuReview) && activeSettings.Fullscreen && ApplyVideo(activeSettings) is { } videoError)
        { activeSettings = activeSettings with { Fullscreen = false }; settingsMessage = videoError; }
        float sceneHeight = options.Height - 152;
        var world = new WorldGeometry(new(24, 82, options.Width - 48, sceneHeight),
            new[] { new Box(78, 100, 18, 13), new Box(options.Width - 98, options.Height - 111, 20, 13) });
        var (moves, accuracy) = MoveData.LoadProfile(Path.Combine(assets, "moves.json"));
        originalMoves = moves; originalAccuracy = accuracy;
        CombatEffects.ValidatePresentation(moves.Values);
        originalSpecies = SpeciesData.Load(Path.Combine(assets, "species.json"), moves);
        var reviewSpecies = options.NewMovesReview ? VisualReview.ExperimentalSpecies(originalSpecies) : originalSpecies;
        foreach (var species in reviewSpecies.Species)
            sprites.Add(species.Id, new(GraphicsDevice, SpeciesData.ResolveAsset(assets, species.SpriteDirectory),
                SpeciesData.ResolveAsset(assets, species.AnimationPath)));
        battle = NewBattle(world, moves, originalSpecies, accuracy);
        field = new(canvas, batch, options.Width, options.Height); hud = new(canvas, options.Width, options.Height); effects = new(canvas, sprites);
        if (!options.DirectArena)
        {
            menu = new(); menu.Load(GraphicsDevice, assets);
            characterSelection = new(originalSpecies, originalMoves);
            settingsScreen = new();
        }
        if (options.DeveloperLab)
        {
            developerLab = new(moves, species: originalSpecies, accuracy: accuracy);
            debugView = new(canvas, options.Width, options.Height);
        }
        if (options.VfxReview || options.ImpactReview || options.MovementReview || options.NewMovesReview)
            visualReview = new(options.Capture ?? throw new ArgumentException("Visual review requires --capture"), world,
                moves, reviewSpecies, sprites, options.ImpactReview, options.MovementReview, accuracy, options.NewMovesReview);
        navigation.ApplyTransitions();
        base.LoadContent();
    }

    private Battle NewBattle(WorldGeometry world, Dictionary<string, MoveDefinition> moves, SpeciesCatalog catalog,
        ProjectileAccuracySettings accuracy, (BehaviorProfile Player, BehaviorProfile Enemy) behaviors = default)
    {
        CombatEffects.ValidatePresentation(moves.Values);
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
            initialControl: options.AutoDemo ? PlayerControlMode.Autonomous : PlayerControlMode.Manual, accuracy: accuracy,
            playerProfile: behaviors.Player, enemyProfile: behaviors.Enemy, balanceTrial: options.BalanceTrial);
    }

    private (NVector2 Left, NVector2 Right) StartingPositions() =>
        (new(options.Width * .34f, options.Height * .53f), new(options.Width * .66f, options.Height * .46f));

    private BattleSimulation NewSimulation(SimulationSettings settings, IReadOnlyDictionary<string, MoveDefinition> moves,
        SpeciesDefinition first, SpeciesDefinition second, ProjectileAccuracySettings accuracy)
    {
        var (left, right) = StartingPositions();
        var arena = new SimulationArena(battle.World.Bounds, battle.World.Obstacles, left.X, left.Y, right.X, right.Y);
        return new(settings with { BalanceTrial = options.BalanceTrial }, arena, moves,
            (first, sprites[first.Id].Clips), (second, sprites[second.Id].Clips), accuracy);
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
        if (options.SpriteReview) { Exit(); return; }
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        // MonoGame issues an initial update with zero elapsed time before its first frame.
        if (dt <= 0) { base.Update(gameTime); return; }
        applicationTime += dt;
        var keys = options.MenuReview ? new KeyboardState() : Keyboard.GetState();
        navigation.ReleaseKeys(keys);
        var bufferedKeys = new HashSet<Keys>();
        while (keyCommands.TryDequeue(out var key)) bufferedKeys.Add(key);
        foreach (var key in keys.GetPressedKeys())
            if (previousKeys.IsKeyUp(key)) bufferedKeys.Add(key);
        if (navigationReview != null)
        {
            bufferedKeys = navigationReview.Advance().ToHashSet(); textCommands.Clear();
        }
        bool Pressed(Keys k) => !navigation.Blocks(k) && developerLab?.Blocks(k) != true &&
            (bufferedKeys.Contains(k) || (keys.IsKeyDown(k) && previousKeys.IsKeyUp(k)));
        var viewport = GraphicsDevice.Viewport;
        var view = CombatViewport.Fit(viewport.Width, viewport.Height, options.Width, options.Height);
        var mouse = Mouse.GetState();
        var menuPointer = options.MenuReview ? new NVector2(-100,-100) : view.ScreenToLogical(new(mouse.X,mouse.Y));
        if (navigation.ApplyTransitions())
        {
            FocusScreen(mouse.LeftButton, menuPointer);
            ConsumeScreenInput(keys); base.Update(gameTime); return;
        }
        if (!navigation.UpdatingStates.Any(state => state.Screen == GameScreen.Arena))
        {
            menuFrames++;
            var screenKeys = bufferedKeys.Where(key => !navigation.Blocks(key)).ToHashSet();
            var button = options.MenuReview ? ButtonState.Released : mouse.LeftButton;
            var action = navigation.Active == GameScreen.CharacterSelection
                ? characterSelection!.RouteInput(menuPointer, button, screenKeys, IsActive || options.MenuReview)
                : navigation.Active == GameScreen.Settings
                ? settingsScreen!.RouteInput(menuPointer, button, screenKeys, IsActive || options.MenuReview, ApplySettings)
                : menu!.RouteInput(navigation.InputStates[^1].Screen, options.Width, options.Height,
                    menuPointer, button, screenKeys, IsActive || options.MenuReview);
            if (navigation.Active == GameScreen.CharacterSelection && action == MenuAction.Confirm)
                sessionSpecies = characterSelection!.SessionCatalog(characterSelection.Selected.Id);
            if (action == MenuAction.Quit) { audio.Clear(); exitReason = "menu"; Exit(); }
            else if (navigation.Navigate(action, keys))
            {
                navigation.ApplyTransitions();
                FocusScreen(button, menuPointer);
            }
            ConsumeScreenInput(keys);
            base.Update(gameTime);
            return; // No battle/AI/clock, sprite, VFX or audio update on menu pages or transition frame.
        }
        if (!navigation.EscapeExits && (IsActive || options.MenuReview) && (Pressed(Keys.Escape) || textCommands.Contains((char)27)))
        {
            navigation.Navigate(MenuAction.Back, keys);
            navigation.ApplyTransitions();
            menu!.Focus(GameScreen.MainMenu, mouse.LeftButton, view.ScreenToLogical(new(mouse.X,mouse.Y))); ConsumeScreenInput(keys);
            base.Update(gameTime); return;
        }
        if (IsActive || options.MenuReview)
        {
            foreach (var key in new[] { Keys.F2, Keys.F3, Keys.F4 })
                if (Pressed(key)) { activeSettings = activeSettings.AudioShortcut(key); SyncAudio(); }
        }
        if (developerLab is { } lab)
        {
            lab.PollSimulation();
            foreach (var key in keys.GetPressedKeys())
                if (previousKeys.IsKeyUp(key)) bufferedKeys.Add(key);
            var visible = view.VisibleArea(viewport.Width, viewport.Height, options.Width, options.Height);
            var labPointer = view.ScreenToLogical(new(mouse.X, mouse.Y));
            var result = lab.RouteInput(visible, labPointer, mouse.LeftButton, keys, bufferedKeys, textCommands, IsActive);
            battle.CaptureAiDecisions = lab.Layers.HasFlag(DebugLayer.Ai);
            if (result != DeveloperLabPanel.InputResult.Pass)
            {
                audio.SetPaused(true);
                if (result == DeveloperLabPanel.InputResult.Apply &&
                    lab.Apply((moves, species, accuracy, behaviors) => NewBattle(battle.World, moves, species ?? originalSpecies, accuracy, behaviors)) is { } replacement)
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
            if (!navigation.Blocks(command) && developerLab?.Blocks(command) != true) commands.Add(command);
        }
        foreach (var key in bufferedKeys) observedInputs.Add(key.ToString());
        foreach (char command in commands) observedInputs.Add("text:" + (int)command);
        if (Pressed(Keys.Escape) || commands.Contains((char)27)) { exitReason = "escape"; Exit(); }
        if (Pressed(Keys.R) || commands.Contains('r')) RestartBattle();
        if (Pressed(Keys.Tab) || commands.Contains('\t')) battle.ToggleControl();
        bool Held(Keys k) => !navigation.Blocks(k) && developerLab?.Blocks(k) != true && (keys.IsKeyDown(k) || bufferedKeys.Contains(k));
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

    private void ConsumeScreenInput(KeyboardState keys)
    {
        textCommands.Clear(); keyCommands.Clear();
        heldActionKeys.RemoveWhere(keys.IsKeyUp); previousKeys = keys;
    }

    private void FocusScreen(ButtonState button, NVector2 pointer)
    {
        if (navigation.Active is GameScreen.MainMenu or GameScreen.Settings or GameScreen.CharacterSelection)
            menu!.Focus(navigation.Active.Value, button, pointer);
        if (navigation.Active == GameScreen.CharacterSelection) characterSelection!.Focus(button, pointer);
        if (navigation.Active == GameScreen.Settings)
        {
            var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            supportedScales = PlayerSettings.AvailableScales(display.Width,display.Height,options.Width,options.Height);
            settingsScreen!.Open(activeSettings, supportedScales, button, pointer, settingsMessage);
        }
    }

    private void SyncAudio() { audio.Enabled = activeSettings.SoundEnabled; audio.Volume = activeSettings.VolumePercent / 100f; }

    private string ApplySettings(PlayerSettings candidate)
    {
        candidate.Validate();
        var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        if (!PlayerSettings.AvailableScales(display.Width,display.Height,options.Width,options.Height).Contains(candidate.WindowScale))
            return "ESCALA INDISPONIVEL NESTE MONITOR";
        if (ApplyVideo(candidate) is { } error) return error;
        activeSettings = candidate; SyncAudio();
        settingsMessage = settingsFile.Save(activeSettings);
        RecordScreen("settings-applied", GameScreen.Settings);
        return settingsMessage;
    }

    // Called only in Update before returning from the UI frame (or LoadContent), never during drawing.
    private string? ApplyVideo(PlayerSettings candidate)
    {
        int oldWidth = graphics.PreferredBackBufferWidth, oldHeight = graphics.PreferredBackBufferHeight;
        bool oldFullscreen = graphics.IsFullScreen;
        try
        {
            var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            graphics.HardwareModeSwitch = false;
            graphics.IsFullScreen = candidate.Fullscreen;
            graphics.PreferredBackBufferWidth = candidate.Fullscreen ? display.Width : options.Width * candidate.WindowScale;
            graphics.PreferredBackBufferHeight = candidate.Fullscreen ? display.Height : options.Height * candidate.WindowScale;
            if (oldFullscreen == graphics.IsFullScreen && oldWidth == graphics.PreferredBackBufferWidth && oldHeight == graphics.PreferredBackBufferHeight &&
                GraphicsDevice.Viewport.Width == oldWidth && GraphicsDevice.Viewport.Height == oldHeight)
                return null;
            graphics.ApplyChanges();
            return null;
        }
        catch (Exception error) when (error is InvalidOperationException or ArgumentException or NotSupportedException or NoSuitableGraphicsDeviceException)
        {
            try
            {
                graphics.IsFullScreen = oldFullscreen;
                graphics.PreferredBackBufferWidth = oldWidth; graphics.PreferredBackBufferHeight = oldHeight;
                graphics.ApplyChanges();
            }
            catch (Exception restoreError) when (restoreError is InvalidOperationException or ArgumentException or NotSupportedException or NoSuitableGraphicsDeviceException)
            {
                try
                {
                    graphics.IsFullScreen = false;
                    graphics.PreferredBackBufferWidth = options.Width; graphics.PreferredBackBufferHeight = options.Height;
                    graphics.ApplyChanges();
                    activeSettings = activeSettings with { Fullscreen = false, WindowScale = 1 };
                }
                catch (Exception fallbackError) when (fallbackError is InvalidOperationException or ArgumentException or NotSupportedException or NoSuitableGraphicsDeviceException)
                { return "VIDEO INDISPONIVEL; NAO FOI POSSIVEL RESTAURAR"; }
            }
            return "FALHA NO VIDEO; MODO UTILIZAVEL RESTAURADO";
        }
    }

    private void EnterScreen(GameScreen screen)
    {
        if (screen == GameScreen.MainMenu) { menu?.ResetMainSelection(); sessionSpecies = null; }
        if (screen == GameScreen.Arena)
        {
            // The initial direct QA/Lab session was already built in LoadContent; later starts are fresh.
            if (!options.DirectArena || arenaSessions > 0)
                RestartBattle(NewBattle(battle.World, originalMoves, sessionSpecies ?? originalSpecies, originalAccuracy));
            arenaSessions++;
        }
        RecordScreen("enter", screen);
    }

    private void ExitScreen(GameScreen screen)
    {
        if (screen == GameScreen.Arena)
        {
            effects.Clear(); audio.Clear(); mouseAimPoint = null; pendingCapture = null;
            foreach (var sprite in sprites.Values) sprite.ResetPose();
        }
        RecordScreen("exit", screen);
        if (screen == GameScreen.Arena) battle.Reset();
    }

    private void RecordScreen(string action, GameScreen screen)
    {
        if (screenTrace.Count < 128) screenTrace.Add(new { action, screen = screen.ToString(), applicationTime,
            settings = activeSettings, viewportWidth = GraphicsDevice.Viewport.Width, viewportHeight = GraphicsDevice.Viewport.Height,
            fullscreen = graphics.IsFullScreen,
            battleTime = battle.Time, playerSpecies = battle.Player.SpeciesId, enemySpecies = battle.Enemy.SpeciesId,
            playerHP = battle.Player.HP, enemyHP = battle.Enemy.HP,
            pp = battle.Player.Moves.Select(move => move.PP).ToArray(), cooldowns = battle.Player.Moves.Select(move => move.Cooldown).ToArray(),
            effects = effects.BurstCount, voices = audio.ActiveVoices });
    }

    private void RequestCapture(string name)
    {
        if (!options.MenuReview && visualReview == null && options.Capture != null && !captures.Contains(name)) pendingCapture = name;
    }

    protected override void Draw(GameTime gameTime)
    {
        if (options.SpriteReview) return;
        var viewport = GraphicsDevice.Viewport;
        var view = CombatViewport.Fit(viewport.Width, viewport.Height, options.Width, options.Height);
        if (navigation.Active != GameScreen.Arena)
        {
            GraphicsDevice.SetRenderTarget(target); GraphicsDevice.Clear(BattlefieldView.Ink);
            batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.NonPremultiplied);
            foreach (var state in navigation.DrawingStates)
            {
                if (state.Screen == GameScreen.CharacterSelection)
                {
                    menu!.DrawBackground(batch, options.Width, options.Height);
                    characterSelection!.Draw(canvas, (id, box) => sprites[id].DrawPreview(batch, box));
                }
                else if (state.Screen == GameScreen.Settings) settingsScreen!.Draw(canvas, options.Width, options.Height);
                else menu!.Draw(canvas, batch, state.Screen, options.Width, options.Height);
            }
            batch.End();
            GraphicsDevice.SetRenderTarget(null); GraphicsDevice.Clear(new Color(10,25,31));
            batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.Opaque);
            batch.Draw(target, new Rectangle(view.X, view.Y, options.Width * view.Scale, options.Height * view.Scale), Color.White);
            batch.End();
            if (navigationReview?.Capture is { } snapshot && options.Capture is { } capturePath && captures.Add(snapshot))
            {
                string file = Path.Combine(Path.GetDirectoryName(capturePath)!, Path.GetFileNameWithoutExtension(capturePath) + "." + snapshot + ".png");
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                using var output = new FileStream(file, FileMode.CreateNew); target.SaveAsPng(output, options.Width, options.Height);
            }
            base.Draw(gameTime); return;
        }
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
                screen = navigation.Active.ToString(), screens = navigation.States.Select(state => state.Screen.ToString()).ToArray(),
                applicationTime, menuFrames, arenaSessions, battleTime = battle.Time,
                startupSettings, activeSettings, supportedScales,
                screenTrace,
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
    { navigation.Shutdown(); menu?.Dispose(); audio?.Dispose(); foreach (var sprite in sprites.Values) sprite.Dispose(); canvas?.Dispose(); target?.Dispose(); batch?.Dispose(); worldRasterizer.Dispose(); base.UnloadContent(); }
}
