using LivingEmerald.Game;
using LivingEmerald.Game.Screens;
using LivingEmerald.Game.VisualEffects;
using Microsoft.Xna.Framework.Input;
using Xunit;
using Pointer = System.Numerics.Vector2;

namespace LivingEmerald.Tests;

public sealed class SettingsTests
{
    [Fact]
    public void DefaultsAndAudioShortcutsUseOneValidatedValue()
    {
        var settings = new PlayerSettings(); Assert.True(settings.SoundEnabled); Assert.Equal(70,settings.VolumePercent);
        Assert.False(settings.Fullscreen); Assert.Equal(3,settings.WindowScale);
        settings = settings.AudioShortcut(Keys.F2).AudioShortcut(Keys.F4);
        Assert.False(settings.SoundEnabled); Assert.Equal(80,settings.VolumePercent);
        for(int i=0;i<20;i++) settings = settings.AudioShortcut(Keys.F4);
        Assert.Equal(100,settings.VolumePercent);
        for(int i=0;i<20;i++) settings = settings.AudioShortcut(Keys.F3);
        Assert.Equal(0,settings.VolumePercent); settings.Validate();
        using var audio = new CombatAudio("missing");
        audio.Enabled = settings.SoundEnabled; audio.Volume = settings.VolumePercent / 100f;
        Assert.Equal(settings.SoundEnabled,audio.Enabled); Assert.Equal(0,audio.Volume);
    }

    [Theory]
    [InlineData(-10,3)] [InlineData(110,3)] [InlineData(75,3)] [InlineData(70,0)] [InlineData(70,5)]
    public void InvalidPreferencesAreRejected(int volume,int scale) =>
        Assert.Throws<InvalidDataException>(() => new PlayerSettings(VolumePercent:volume,WindowScale:scale).Validate());

    [Fact]
    public void MissingFileUsesDefaultsAndRoundTripPersistsWithoutChangingOtherFiles()
    {
        using var folder = new Folder(); var file = new SettingsFile(folder.Path);
        Assert.Equal(new(),file.Load()); Assert.False(File.Exists(file.FilePath));
        var expected = new PlayerSettings(false,80,true,2);
        Assert.Equal("APLICADO E SALVO",file.Save(expected));
        Assert.Equal(expected,new SettingsFile(folder.Path).Load());
        Assert.EndsWith(System.IO.Path.Combine("Battle-Creatures","settings.json"),file.FilePath);
        Assert.DoesNotContain("DeveloperLab",file.FilePath);
    }

    [Theory]
    [InlineData("broken")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{\"soundEnabled\":true,\"volumePercent\":75,\"fullscreen\":false,\"windowScale\":3}")]
    [InlineData("{\"soundEnabled\":true,\"volumePercent\":70,\"fullscreen\":false,\"windowScale\":3,\"unknown\":1}")]
    public void InvalidFileIsUntouchedAtStartupAndBackedUpOnlyOnExplicitApply(string content)
    {
        using var folder = new Folder(); var file = new SettingsFile(folder.Path);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file.FilePath)!); File.WriteAllText(file.FilePath,content);
        Assert.Equal(new(),file.Load()); Assert.NotEmpty(file.Message); Assert.Equal(content,File.ReadAllText(file.FilePath));
        Assert.Empty(Directory.GetFiles(System.IO.Path.GetDirectoryName(file.FilePath)!,"*.bak"));
        file.Save(new(VolumePercent:80));
        string backup = Assert.Single(Directory.GetFiles(System.IO.Path.GetDirectoryName(file.FilePath)!,"*.bak"));
        Assert.Equal(content,File.ReadAllText(backup)); Assert.Equal(80,file.Load().VolumePercent);
    }

    [Fact]
    public void DiagnosticIsolationAndExplicitScalePrecedencePreservePersonalData()
    {
        using var folder = new Folder(); var personal = new SettingsFile(folder.Path); var saved = new PlayerSettings(false,20,true,4);
        personal.Save(saved); string original = File.ReadAllText(personal.FilePath);
        var isolated = new SettingsFile(folder.Path,isolated:true);
        Assert.Equal(new(),isolated.Load()); isolated.Save(new()); Assert.Equal(original,File.ReadAllText(personal.FilePath));
        var explicitOptions = GameOptions.Parse(["--scale","2","--width","640","--height","360"]);
        var startup = PlayerSettings.Startup(saved,explicitOptions,[1,2]);
        Assert.Equal(saved with { WindowScale=2, Fullscreen=false },startup);
        Assert.Equal((640,360),(explicitOptions.Width,explicitOptions.Height));
        Assert.Equal(new(),PlayerSettings.Startup(saved,GameOptions.Parse(["--auto-demo"]),[1,2,3]));
        Assert.Equal(saved with { WindowScale=3 },PlayerSettings.Startup(saved,new(),[1,2,3]));
    }

    [Fact]
    public void WindowScalesRespectUsableMonitorAreaAndMouseTransformRemainsInteger()
    {
        Assert.Equal(new[]{1,2,3},PlayerSettings.AvailableScales(1920,1080));
        Assert.Equal(new[]{1,2,3,4},PlayerSettings.AvailableScales(2560,1440));
        Assert.Empty(PlayerSettings.AvailableScales(400,240));
        foreach(int scale in new[]{1,2,3,4})
        {
            var view = CombatViewport.Fit(480*scale+50,270*scale+40,480,270);
            Assert.Equal(scale,view.Scale);
            Assert.Equal(new Pointer(200,100),view.ScreenToLogical(new(view.X+200*scale,view.Y+100*scale)));
        }
    }

    private static MenuAction Input(SettingsScreen screen, Func<PlayerSettings,string> apply, params Keys[] keys) =>
        screen.RouteInput(new(-100,-100),ButtonState.Released,keys.ToHashSet(),true,apply);
    private static void Click(SettingsScreen screen,int id, Func<PlayerSettings,string> apply,bool active=true)
    {
        var box=SettingsScreen.Box(id); var point=new Pointer(box.Center.X,box.Center.Y);
        screen.RouteInput(point,ButtonState.Pressed,new HashSet<Keys>(),active,apply);
        screen.RouteInput(point,ButtonState.Released,new HashSet<Keys>(),active,apply);
    }

    [Fact]
    public void DraftApplyCancelAndDefaultsHaveExplicitLifecycle()
    {
        var active = new PlayerSettings(false,20,true,2); var screen = new SettingsScreen(); int applied=0;
        string Apply(PlayerSettings candidate) { active=candidate; applied++; return "SALVO"; }
        screen.Open(active,[1,2,3],ButtonState.Released,new(-100,-100));
        Click(screen,4,Apply); Assert.Equal(30,screen.Draft.VolumePercent); Assert.Equal(20,active.VolumePercent);
        screen.RouteInput(new(390,140),ButtonState.Pressed,new HashSet<Keys>(),true,Apply);
        screen.RouteInput(new(390,140),ButtonState.Released,new HashSet<Keys>(),true,Apply);
        Assert.Equal(20,screen.Draft.VolumePercent);
        Assert.Equal(MenuAction.Back,Input(screen,Apply,Keys.Escape)); Assert.Equal(0,applied);
        screen.Open(active,[1,2,3],ButtonState.Released,new(-100,-100)); Assert.Equal(20,screen.Draft.VolumePercent);
        Click(screen,6,Apply); Assert.Equal(new(),screen.Draft); Assert.Equal(0,applied);
        Click(screen,5,Apply); Assert.Equal(1,applied); Assert.Equal(new(),active); Assert.Equal("SALVO",screen.Message);
        Click(screen,0,Apply); Input(screen,Apply,Keys.Down); Input(screen,Apply,Keys.Down); Input(screen,Apply,Keys.Down);
        Assert.Equal(3,screen.Focused); Input(screen,Apply,Keys.Enter); Assert.False(screen.Draft.SoundEnabled);
        Input(screen,Apply,Keys.Down); Input(screen,Apply,Keys.Left); Assert.Equal(60,screen.Draft.VolumePercent);
    }

    [Fact]
    public void MouseFocusLossHeldClicksAndGraphicalFailureDoNotApplyUnintentionally()
    {
        var screen = new SettingsScreen(); var active=new PlayerSettings(); int applied=0;
        string Apply(PlayerSettings candidate) { applied++; return "FALHA NO VIDEO"; }
        var box=SettingsScreen.Box(5); var point=new Pointer(box.Center.X,box.Center.Y);
        screen.Open(active,[1,2,3],ButtonState.Pressed,point);
        screen.RouteInput(point,ButtonState.Released,new HashSet<Keys>(),true,Apply); Assert.Equal(0,applied);
        screen.RouteInput(point,ButtonState.Pressed,new HashSet<Keys>(),true,Apply);
        screen.RouteInput(point,ButtonState.Pressed,new HashSet<Keys>(),false,Apply);
        screen.RouteInput(point,ButtonState.Released,new HashSet<Keys>(),true,Apply); Assert.Equal(0,applied);
        Click(screen,1,Apply); Click(screen,3,Apply); Assert.True(screen.Draft.Fullscreen);
        Click(screen,5,Apply); Assert.Equal(1,applied); Assert.Equal("FALHA NO VIDEO",screen.Message); Assert.False(active.Fullscreen);
        Click(screen,2,Apply); Assert.Equal(2,screen.Category);
        Assert.Equal(MenuAction.Back,Input(screen,Apply,Keys.Escape));
    }

    private sealed class Folder : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(),"BattleCreaturesSettingsTests",Guid.NewGuid().ToString("N"));
        public void Dispose() { if(Directory.Exists(Path)) Directory.Delete(Path,true); }
    }
}
