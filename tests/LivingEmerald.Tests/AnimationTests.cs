using System.Buffers.Binary;
using LivingEmerald.Core;
using Xunit;

namespace LivingEmerald.Tests;

public sealed class AnimationTests
{
    [Theory]
    [InlineData("0258")]
    [InlineData("0007")]
    public void ImportedAnimationsMatchOriginalDimensionsAndHaveEightDirections(string species)
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "assets/sprites", species);
        var clips = AnimationClip.Load(Path.Combine(folder, "AnimData.xml"));
        foreach (string name in new[] { "Idle", "Walk", "Attack", "Shoot", "Hurt", "Faint", "Charge" })
        {
            var c = clips[name];
            foreach (string kind in new[] { "Anim", "Offsets", "Shadow" })
            {
                byte[] png = File.ReadAllBytes(Path.Combine(folder, name + "-" + kind + ".png"));
                Assert.Equal(c.Width * c.Ticks.Length, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4)));
                Assert.Equal(c.Height * 8, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4)));
            }
            Assert.True(c.Duration > 0); Assert.InRange(c.HitTime, 0, c.Duration);
        }
        Assert.Equal(clips["Attack"].Ticks, clips["Strike"].Ticks);
    }
    [Fact] public void FrameDurationsAndHitEventArePreserved()
    {
        var clip = new AnimationClip("test", 24, 40, [2, 6, 3], 2, 0, 2);
        Assert.Equal(0, clip.FrameAt(1d / 60, true));
        Assert.Equal(1, clip.FrameAt(3d / 60, true));
        Assert.Equal(2, clip.FrameAt(9d / 60, true));
        Assert.Equal(0, clip.FrameAt(12d / 60, true));
        Assert.Equal(2, clip.FrameAt(100, false));
        Assert.Equal(8d / 60, clip.HitTime, 6);
    }
}
