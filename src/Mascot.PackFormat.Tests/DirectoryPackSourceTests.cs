using Mascot.Core;
using Mascot.PackFormat;
using Xunit;

namespace Mascot.PackFormat.Tests;

public class DirectoryPackSourceTests
{
    [Fact]
    public void LoadsGeneratedSamplePackEndToEnd()
    {
        string root = Path.Combine(Path.GetTempPath(), "mascot-e2e-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "sprites"));
        Directory.CreateDirectory(Path.Combine(root, "audio"));
        try
        {
            SamplePackWriter.Write(root);

            MascotPack pack = new DirectoryPackSource(root).Load();
            Assert.Equal("sample-pet", pack.Id);
            Assert.Equal(16, pack.FrameWidth);
            Assert.Equal(AnimationKinds.Count, pack.Animations.Count);
            Assert.Equal(AnimationKind.Idle, pack.Animations[(int)AnimationKind.Idle].Kind);
            Assert.Equal(AnimationKind.Walk, pack.Animations[(int)AnimationKind.Walk].Kind);
            Assert.Empty(pack.Animations[(int)AnimationKind.Click].Frames);
            MascotFrame frame = pack.Animations[(int)AnimationKind.Idle].Frames[0];
            Assert.Equal(16, frame.Width);
            Assert.Equal(255, frame.Alpha[0]);
            Assert.Equal(80, frame.Rgb[0]);  // idle R
            Assert.Equal(160, frame.Rgb[1]); // idle G
            Assert.Equal(240, frame.Rgb[2]); // idle B
            Assert.Equal(8000, pack.Audio[0].SampleRate);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
