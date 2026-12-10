using System.Numerics;
using LivingEmerald.Core;
using LivingEmerald.Game;
using LivingEmerald.Game.VisualEffects;
using Xunit;

namespace LivingEmerald.Tests;

public sealed class ImpactTests
{
    private const float Dt = 1f / 60;
    private static readonly string Assets = Path.Combine(AppContext.BaseDirectory, "assets");
    private static Battle Create(Vector2? player = null, Vector2? enemy = null, WorldGeometry? world = null,
        Dictionary<string, MoveDefinition>? moves = null)
    {
        var b = new Battle(world ?? new(new(0, 0, 600, 300)), moves ?? MoveData.Load(Path.Combine(Assets, "moves.json")),
            AnimationClip.Load(Path.Combine(Assets, "sprites/0258/AnimData.xml")),
            AnimationClip.Load(Path.Combine(Assets, "sprites/0007/AnimData.xml")), player ?? new(200, 150), enemy ?? new(250, 150));
        CombatTests.FreezeEnemy(b);
        return b;
    }
    private static CombatEvent Hit(Battle b, int slot = 1)
    {
        b.SetManualAim(b.Enemy.Position - b.Player.Position); Assert.True(b.Order(slot));
        for (int i = 0; i < 180; i++)
        {
            b.Update(Dt);
            var hit = b.Events.FirstOrDefault(e => e.Kind == "hit");
            if (hit != null) return hit;
        }
        throw new Exception("Expected actual impact");
    }
    [Theory]
    [InlineData(1, 0)] [InlineData(-1, 0)] [InlineData(0, -1)] [InlineData(1, -1)]
    public void ImpulseUsesRealDirectionAndDeceleratesWithoutTeleport(float x, float y)
    {
        var b = Create(); var actor = b.Enemy; Vector2 start = actor.Position;
        actor.Push(new(x, y), 12); float previousStep = float.MaxValue;
        for (int i = 0; i < 10; i++)
        {
            var before = actor.Position; actor.MovePush(b.World, b.Player, Dt);
            float step = Vector2.Distance(before, actor.Position);
            Assert.InRange(step, 0, 3); Assert.True(step <= previousStep + .0001f); previousStep = step;
        }
        Assert.InRange(Vector2.Distance(start + Vector2.Normalize(new(x, y)) * 12, actor.Position), 0, .001f);
        Assert.Equal(0, actor.KnockbackRemaining);
    }
    [Fact] public void PerMoveConfigurationChangesOnlyImpulseStrength()
    {
        var moves = MoveData.Load(Path.Combine(Assets, "moves.json"));
        moves["water-gun"] = moves["water-gun"] with { Impact = new(20, 0, 0, 0) };
        var b = Create(moves: moves); Vector2 start = b.Enemy.Position;
        var hit = Hit(b); for (int i = 0; i < 20; i++) b.Update(Dt);
        Assert.Equal(5, hit.HpLost); Assert.Equal(155, b.Enemy.HP);
        Assert.InRange(b.Enemy.Position.X - start.X, 19.999f, 20.001f);
    }
    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void PushRespectsWallStoneAndOtherBody(int situation)
    {
        var world = new WorldGeometry(new(0, 0, 300, 200), situation == 1 ? [new(260, 100, 15, 60)] : []);
        var b = Create(new(situation == 2 ? 280 : 100, 150), new(situation == 0 ? 289 : 250, 150), world);
        var actor = b.Enemy; actor.Push(Vector2.UnitX, 24);
        for (int i = 0; i < 20; i++)
        {
            var before = actor.Position; actor.MovePush(world, b.Player, Dt);
            Assert.False(world.Blocked(actor.Position, actor.Radius));
            Assert.True(Vector2.Distance(actor.Position, b.Player.Position) >= 15.999f);
            Assert.InRange(Vector2.Distance(before, actor.Position), 0, 5.5f);
        }
        Assert.True(actor.Position.X <= (situation == 0 ? 292 : situation == 1 ? 252 : 264) + .001f);
    }
    [Fact] public void OpposingInputCannotCancelPushButStrafingRemainsAvailable()
    {
        var b = Create(); var actor = b.Player; actor.Push(Vector2.UnitX, 12); var start = actor.Position;
        b.World.MoveFighter(actor, b.Enemy, new(-1, -1), actor.MoveSpeed, Dt);
        actor.MovePush(b.World, b.Enemy, Dt);
        Assert.True(actor.Position.X > start.X); Assert.True(actor.Position.Y < start.Y);
    }
    [Fact] public void ConsecutivePushReplacesDirectionAndDoesNotQueueDuration()
    {
        var b = Create(); var actor = b.Enemy; actor.Push(Vector2.UnitX, 12); actor.MovePush(b.World, b.Player, Dt);
        var before = actor.Position;
        for (int i = 0; i < 100; i++) actor.Push(-Vector2.UnitY, 7);
        Assert.Equal(Fighter.KnockbackDuration, actor.KnockbackRemaining);
        for (int i = 0; i < 20; i++) actor.MovePush(b.World, b.Player, Dt);
        Assert.Equal(before.X, actor.Position.X); Assert.InRange(before.Y - actor.Position.Y, 6.999f, 7.001f);
    }
    [Fact] public void MissesAndAttributeChangesHaveNoPhysicalFeedback()
    {
        var b = Create(); b.SetManualAim(-Vector2.UnitX); b.Order(1);
        for (int i = 0; i < 180; i++) b.Update(Dt);
        Assert.Equal(160, b.Enemy.HP); Assert.Equal(0, b.HitstopRemaining); Assert.Equal(0, b.Enemy.KnockbackRemaining);
        var attribute = Create(); var e = Hit(attribute, 3);
        Assert.Equal(0, e.HpLost); Assert.Equal(0, attribute.HitstopRemaining); Assert.Equal(0, attribute.Enemy.KnockbackRemaining);
        Assert.True(attribute.Enemy.Multiplier(AttributeKind.Attack) < 1);
    }
    [Fact] public void HitstopFreezesCombatTimersProjectilesAndCommittedActionsThenResumes()
    {
        var b = Create(); Hit(b);
        var phase = b.Player.PhaseTime; var enemyPhase = b.Enemy.PhaseTime;
        var time = b.Time; var cooldown = b.Player.Moves[1].Cooldown; var position = b.Enemy.Position;
        var active = b.Enemy.Active;
        var shot = new Projectile(b.Player, b.Player.Moves[1].Definition, new(350, 60), Vector2.UnitX); b.Projectiles.Add(shot);
        Vector2 shotPosition = shot.Position;
        b.Update(Dt);
        Assert.True(b.PausedThisUpdate); Assert.Equal(0, b.AdvancedTime);
        Assert.Equal(time, b.Time); Assert.Equal(phase, b.Player.PhaseTime); Assert.Equal(enemyPhase, b.Enemy.PhaseTime);
        Assert.Equal(cooldown, b.Player.Moves[1].Cooldown); Assert.Equal(position, b.Enemy.Position);
        Assert.Equal(shotPosition, shot.Position); Assert.Same(active, b.Enemy.Active);
        b.Update(Dt);
        Assert.False(b.PausedThisUpdate); Assert.True(b.Time > time); Assert.True(b.Player.Moves[1].Cooldown < cooldown);
        Assert.NotEqual(position, b.Enemy.Position); Assert.NotEqual(shotPosition, shot.Position); Assert.Same(active, b.Enemy.Active);
    }
    [Theory] [InlineData(17, 1)] [InlineData(33, 2)] [InlineData(50, 3)]
    public void HitstopUsesBoundedWholeUpdates(float ms, int frames)
    {
        var moves = MoveData.Load(Path.Combine(Assets, "moves.json"));
        moves["water-gun"] = moves["water-gun"] with { Impact = new(5, ms, 80, .5f) };
        var b = Create(moves: moves); Hit(b); float time = b.Time;
        for (int i = 0; i < frames; i++) { b.Update(Dt); Assert.True(b.PausedThisUpdate); Assert.Equal(time, b.Time); }
        b.Update(Dt); Assert.False(b.PausedThisUpdate);
    }
    [Fact] public void MultipleImpactsUseMaximumStopAndNeverDuplicateDamage()
    {
        var b = Create(); var move = b.Player.Moves[1].Definition;
        for (int i = 0; i < 2; i++) b.Projectiles.Add(new(b.Player, move, b.Enemy.Position - Vector2.UnitX * 12, Vector2.UnitX));
        b.Update(Dt); Assert.Equal(150, b.Enemy.HP); Assert.Equal(2, b.Hits);
        Assert.InRange(b.HitstopRemaining, 0, 1f / 60 + .00001f);
        for (int i = 0; i < 40; i++) b.Update(Dt);
        Assert.Equal(150, b.Enemy.HP); Assert.Equal(2, b.Hits);
    }
    [Fact] public void InputDuringStopIsCapturedAndStartsOnceAfterResume()
    {
        var b = Create(); var move = b.Enemy.Moves[1].Definition;
        b.Projectiles.Add(new(b.Enemy, move, b.Player.Position + Vector2.UnitX * 12, -Vector2.UnitX));
        b.Update(Dt); Assert.True(b.HitstopRemaining > 0);
        int pp = b.Player.Moves[2].PP;
        b.SetManualAim(Vector2.UnitY); b.Order(2); b.Order(2); b.SetManualMovement(Vector2.UnitY);
        b.Update(Dt); Assert.True(b.PausedThisUpdate); Assert.Equal(pp, b.Player.Moves[2].PP);
        b.Update(Dt); Assert.Equal(pp - 1, b.Player.Moves[2].PP); Assert.Equal(Vector2.UnitY, b.Player.Aim);
        Assert.Single(b.Events, e => e.Kind == "prepare" && e.SourceId == b.Player.SpeciesId);
    }
    [Fact] public void LethalDamageReportsOnlyLostHpAndFinishedBattleCannotMoveOrHitAgain()
    {
        var b = Create(); b.Enemy.TakeDamage(157); var hit = Hit(b);
        Assert.Equal(3, hit.HpLost); Assert.True(b.Finished); Assert.Empty(b.Projectiles);
        var state = new EffectTimeline(); state.Add(hit, hit.Position, hit.Position);
        Assert.Equal("-3", Assert.Single(state.Bursts, e => e.Kind == "number").Text);
        var player = b.Player.Position; var enemy = b.Enemy.Position;
        for (int i = 0; i < 100; i++) b.Update(Dt);
        Assert.Equal(player, b.Player.Position); Assert.Equal(enemy, b.Enemy.Position);
        Assert.Equal(1, b.Hits); Assert.Equal(0, b.Enemy.KnockbackRemaining);
    }
    [Fact] public void ResetClearsAllImpactStateAndPresentation()
    {
        var b = Create(); var e = Hit(b); var feedback = new ImpactFeedback(); feedback.Add(e); feedback.Update(Dt);
        var effects = new EffectTimeline(); effects.Add(e, e.Position, e.Position);
        Assert.True(feedback.FlashCount > 0); Assert.True(b.Enemy.KnockbackRemaining > 0);
        b.Reset(); feedback.Clear(); effects.Clear();
        Assert.Equal(0, b.HitstopRemaining); Assert.Equal(0, b.Player.KnockbackRemaining); Assert.Equal(0, b.Enemy.KnockbackRemaining);
        Assert.Equal(Vector2.Zero, feedback.Offset); Assert.Equal(0, feedback.FlashCount); Assert.Empty(effects.Bursts);
    }
    [Fact] public void FlashShakeAndNumbersRequireActualHpLossAndExpire()
    {
        var feedback = new ImpactFeedback(); var state = new EffectTimeline();
        var hit = new CombatEvent("hit", Vector2.Zero, Element.Water, "-500", "water-gun", Outcome: "pokemon",
            HpLost: 0, TargetId: "0007", Feedback: new(5, 17, 80, .5f));
        feedback.Add(hit); state.Add(hit, Vector2.Zero, Vector2.Zero);
        Assert.Equal(0, feedback.FlashCount); Assert.DoesNotContain(state.Bursts, e => e.Kind == "number");
        for (int i = 0; i < 100; i++) feedback.Add(hit with { HpLost = 2 });
        feedback.Update(Dt); Assert.Equal(1, feedback.FlashCount); Assert.Equal(1, Math.Abs(feedback.Offset.X));
        feedback.Update(.3f); Assert.Equal(Vector2.Zero, feedback.Offset); Assert.Equal(0, feedback.FlashCount);
    }
    [Theory] [InlineData(1440, 810, 1, -1)] [InlineData(1550, 900, -2, 1)] [InlineData(960, 540, 0, 0)]
    public void MouseWorldConversionCancelsIntegerShakeAndLetterbox(int width, int height, int x, int y)
    {
        var shake = new Vector2(x, y); var screenLogical = new Vector2(300, 130);
        int scale = Math.Max(1, Math.Min(width / 480, height / 270));
        var screen = screenLogical * scale + new Vector2((width - 480 * scale) / 2, (height - 270 * scale) / 2);
        var world = CombatViewport.ScreenToWorld(screen, width, height, 480, 270, shake);
        Assert.Equal(screenLogical, world + shake);
    }
    [Fact] public void VisualConsumersCannotChangeEnabledImpactSimulation()
    {
        var feedback = new ImpactFeedback(); var state = new EffectTimeline();
        var without = VisualRegressionTests.ReplayDigest(impactPhysicsEnabled: true);
        var with = VisualRegressionTests.ReplayDigest(b =>
        {
            feedback.Update(Dt); state.Update(Dt);
            foreach (var e in b.Events) { feedback.Add(e); state.Add(e, e.Position, e.Position); }
        }, impactPhysicsEnabled: true);
        Assert.Equal(without, with);
    }
    [Fact] public void FlashMaskPreservesEveryAlphaValueAndDoesNotEditOriginalPixels()
    {
        var original = Enumerable.Range(0, 256).Select(a => new Microsoft.Xna.Framework.Color(12, 31, 70, a)).ToArray();
        var mask = SpriteSet.FlashPixels(original);
        for (int i = 0; i < 256; i++)
        {
            Assert.Equal(original[i].A, mask[i].A); Assert.Equal(255, mask[i].R); Assert.Equal(255, mask[i].G); Assert.Equal(255, mask[i].B);
            Assert.Equal(12, original[i].R); Assert.Equal(31, original[i].G); Assert.Equal(70, original[i].B);
        }
    }
    [Theory] [InlineData(-1, -1)] [InlineData(1, 1)]
    public void DiagonalPushAtCornerCannotLeaveMapOrOverlap(float x, float y)
    {
        var b = Create(new(150, 150), new(x < 0 ? 9 : 291, y < 0 ? 9 : 191), new(new(0, 0, 300, 200)));
        b.Enemy.Push(new(x, y), 24);
        for (int i = 0; i < 20; i++) { b.Enemy.MovePush(b.World, b.Player, Dt); Assert.False(b.World.Blocked(b.Enemy.Position, 8)); }
    }
    [Fact] public void TailWhipAppliesDefenseWithoutImpulseFlashOrStop()
    {
        var b = Create(); b.Enemy.Active = null; b.Enemy.State = BrainState.Idle; b.Enemy.PendingSlot = 3;
        b.TryStart(b.Enemy, b.Player);
        for (int i = 0; i < 70; i++) b.Update(Dt);
        var e = Assert.Single(b.Events, e => e.Kind == "hit" && e.MoveId == "tail-whip");
        Assert.Equal(0, e.HpLost); Assert.Equal(0, b.Player.KnockbackRemaining); Assert.Equal(0, b.HitstopRemaining);
        Assert.Equal(160, b.Player.HP); Assert.True(b.Player.Multiplier(AttributeKind.Defense) < 1);
        var feedback = new ImpactFeedback(); feedback.Add(e); Assert.Equal(0, feedback.FlashCount); Assert.False(feedback.Shaking);
    }
    [Fact] public void ChangingModeDuringHitstopWaitsForResume()
    {
        var b = Create(); var move = b.Enemy.Moves[1].Definition;
        b.Projectiles.Add(new(b.Enemy, move, b.Player.Position + Vector2.UnitX * 12, -Vector2.UnitX));
        b.Update(Dt); b.ToggleControl();
        Assert.Equal(PlayerControlMode.Manual, b.ControlMode); Assert.Equal(PlayerControlMode.Autonomous, b.PendingControlMode);
        b.Update(Dt); Assert.Equal(PlayerControlMode.Manual, b.ControlMode);
        b.Update(Dt); Assert.Equal(PlayerControlMode.Autonomous, b.ControlMode);
    }
}
