using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using LivingEmerald.Core;
using LivingEmerald.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace LivingEmerald.Tests;

public sealed class SpriteResourceTests
{
    private const string Physical = "<Anim><Name>Charge</Name><FrameWidth>4</FrameWidth><FrameHeight>6</FrameHeight>" +
        "<RushFrame>0</RushFrame><HitFrame>1</HitFrame><ReturnFrame>2</ReturnFrame>" +
        "<Durations><Duration>2</Duration><Duration>6</Duration><Duration>3</Duration></Durations></Anim>";

    private static Dictionary<string, AnimationClip> Read(string entries)
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xml");
        try
        {
            File.WriteAllText(path, "<AnimData><Anims>" + entries + "</Anims></AnimData>");
            return AnimationClip.Load(path);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void ChainedAliasesKeepLogicalNamesAndPhysicalSourceWithResolvedMetadata()
    {
        var clips = Read(Physical + "<Anim><Name>Shoot</Name><CopyOf>Charge</CopyOf></Anim>" +
            "<Anim><Name>Beam</Name><CopyOf>Shoot</CopyOf></Anim>");
        foreach (string name in new[] { "Shoot", "Beam" })
        {
            var clip = clips[name];
            Assert.Equal(name, clip.Name); Assert.Equal("Charge", clip.ResourceName);
            Assert.Equal((4, 6, 0, 1, 2), (clip.Width, clip.Height, clip.RushFrame, clip.HitFrame, clip.ReturnFrame));
            Assert.Equal(clips["Charge"].Ticks, clip.Ticks);
            Assert.Equal(2d / 60, clip.HitTime, 7);
            Assert.Equal(clips["Charge"].Duration, clip.Duration);
            // Physical presentation identity is not a change to the historical simulation export schema.
            Assert.DoesNotContain("ResourceName", JsonSerializer.Serialize(clip));
        }
    }

    [Theory]
    [InlineData("<Anim><Name>Shoot</Name><CopyOf>Missing</CopyOf></Anim>", "Missing")]
    [InlineData("<Anim><Name>Shoot</Name><CopyOf>Shoot</CopyOf></Anim>", "Cyclic")]
    [InlineData("<Anim><Name>A</Name><CopyOf>B</CopyOf></Anim><Anim><Name>B</Name><CopyOf>A</CopyOf></Anim>", "Cyclic")]
    [InlineData("<Anim><Name>A</Name><CopyOf>Missing</CopyOf></Anim><Anim><Name>A</Name><CopyOf>Missing</CopyOf></Anim>", "duplicate")]
    [InlineData("<Anim><Name>../A</Name><CopyOf>Missing</CopyOf></Anim>", "Invalid")]
    public void InvalidAliasesAndNamesHaveExplicitErrors(string xml, string message) =>
        Assert.Contains(message, Assert.Throws<InvalidDataException>(() => Read(xml)).Message);

    [Theory]
    [InlineData("<FrameWidth>4</FrameWidth>", "<FrameWidth>0</FrameWidth>")]
    [InlineData("<FrameHeight>6</FrameHeight>", "<FrameHeight>-1</FrameHeight>")]
    [InlineData("<Duration>2</Duration>", "<Duration>0</Duration>")]
    [InlineData("<HitFrame>1</HitFrame>", "<HitFrame>3</HitFrame>")]
    [InlineData("<RushFrame>0</RushFrame>", "<RushFrame>-1</RushFrame>")]
    [InlineData("<ReturnFrame>2</ReturnFrame>", "<ReturnFrame>3</ReturnFrame>")]
    [InlineData("<HitFrame>1</HitFrame>", "<HitFrame>oops</HitFrame>")]
    public void InvalidDimensionsDurationsAndMarkersAreRejected(string before, string after) =>
        Assert.Throws<InvalidDataException>(() => Read(Physical.Replace(before, after)));

    [Fact]
    public void MissingHitFrameStillUsesLastFrameRatherThanReturnFrame()
    {
        var clip = Read(Physical.Replace("<HitFrame>1</HitFrame>", "").Replace("<ReturnFrame>2", "<ReturnFrame>0"))["Charge"];
        Assert.Null(clip.HitFrame); Assert.Equal(8d / 60, clip.HitTime, 7);
    }

    [Theory]
    [InlineData(8, 8, 8, 8, 8, 8, true)]
    [InlineData(8, 64, 8, 64, 8, 64, true)]
    [InlineData(7, 8, 7, 8, 7, 8, false)]
    [InlineData(8, 7, 8, 7, 8, 7, false)]
    [InlineData(8, 16, 8, 16, 8, 16, false)]
    [InlineData(8, 8, 7, 8, 8, 8, false)]
    [InlineData(8, 8, 8, 8, 8, 7, false)]
    public void SheetDimensionsAndMatchingTriosAreValidated(int width, int height, int sw, int sh, int ow, int oh, bool valid)
    {
        var clip = new AnimationClip("test", 4, 8, [2, 3], 1, 0, 1);
        if (valid) Assert.Equal(height / 8, SpriteSet.ValidateDimensions(clip, width, height, sw, sh, ow, oh));
        else Assert.Throws<InvalidDataException>(() => SpriteSet.ValidateDimensions(clip, width, height, sw, sh, ow, oh));
    }

    [Fact]
    public void MarkersRetainPerFrameCoordinatesAndHistoricalFallbacks()
    {
        var clip = new AnimationClip("test", 4, 4, [2, 3], 1, 0, 1);
        var shadow = new Color[32]; var offsets = new Color[32];
        shadow[25] = Color.White; shadow[30] = Color.White;
        offsets[2] = Color.Black; offsets[18] = Color.Lime;
        offsets[23] = Color.Lime; // second head falls back to its center
        var markers = SpriteSet.ReadAnchors(clip, 1, shadow, offsets);
        Assert.Equal(new Vector2(1, 3), markers.Feet[0, 0]);
        Assert.Equal(new Vector2(2, 3), markers.Feet[0, 1]);
        Assert.Equal(new Vector2(2, 0), markers.Heads[0, 0]);
        Assert.Equal(new Vector2(3, 2), markers.Heads[0, 1]);
        Assert.Equal(1, markers.HeadFallbacks); Assert.Equal(0, markers.CenterFallbacks);
        offsets[23] = Color.Transparent;
        var fallback = SpriteSet.ReadAnchors(clip, 1, shadow, offsets);
        Assert.Equal(new Vector2(2, 2), fallback.Heads[0, 1]); Assert.Equal(1, fallback.CenterFallbacks);
        shadow[30] = Color.Transparent;
        Assert.Contains("row 0, frame 1", Assert.Throws<InvalidDataException>(() => SpriteSet.ReadAnchors(clip, 1, shadow, offsets)).Message);
        Assert.Throws<InvalidDataException>(() => SpriteSet.ReadAnchors(clip, 1, [], offsets));
    }

    [Theory]
    [InlineData("0252", 18, "Charge")]
    [InlineData("0255", 21, "Shoot")]
    public void NewResourcesResolveActualFilesWithoutDuplicatingAliasPngs(string id, int pngCount, string shootSource)
    {
        string folder = Path.Combine(BattleSpecies.Assets, "sprites", id);
        var clips = AnimationClip.Load(Path.Combine(folder, "AnimData.xml"));
        Assert.Equal(shootSource, clips["Shoot"].ResourceName);
        Assert.Equal("Shoot", clips["Shoot"].Name);
        Assert.Equal(pngCount, Directory.GetFiles(folder, "*.png").Length);
        foreach (string name in SpriteSet.RequiredAnimations)
        {
            var clip = clips[name];
            var dimensions = new List<(int W, int H)>();
            foreach (string kind in new[] { "Anim", "Offsets", "Shadow" })
            {
                string path = SpeciesData.ResolveAsset(folder, clip.ResourceName + "-" + kind + ".png");
                byte[] png = File.ReadAllBytes(path);
                dimensions.Add((BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4)), BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4))));
            }
            Assert.Equal(8, SpriteSet.ValidateDimensions(clip, dimensions[0].W, dimensions[0].H,
                dimensions[2].W, dimensions[2].H, dimensions[1].W, dimensions[1].H));
            Assert.Throws<InvalidDataException>(() => SpeciesData.ResolveAsset(folder, clip.ResourceName.ToLowerInvariant() + "-Anim.png"));
        }
        if (id == "0252") Assert.False(File.Exists(Path.Combine(folder, "Shoot-Anim.png")));
    }

    [Fact]
    public void EveryImportedResourceMatchesItsRecordedOriginalBytes()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(BattleSpecies.Assets, "provenance", "imported-assets.json")));
        int added = 0;
        foreach (var entry in manifest.RootElement.EnumerateArray())
        {
            string relative = entry.GetProperty("path").GetString()!;
            string path = Path.Combine(BattleSpecies.Assets, relative["assets/".Length..]);
            Assert.Equal(entry.GetProperty("sha256").GetString(), Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))));
            if (relative.Contains("/0252/") || relative.Contains("/0255/"))
            {
                added++;
                Assert.Contains("b4fc2f503bb6a282f610d0cd579531eeed861238", entry.GetProperty("source").GetString());
            }
        }
        Assert.Equal(43, added);
        Assert.Equal(new[] { "0258", "0007", "0252", "0255" }, BattleSpecies.Catalog.Species.Select(s => s.Id));
    }
}
