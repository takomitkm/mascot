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
            Assert.Single(pack.Animations);
            MascotFrame frame = pack.Animations[0].Frames[0];
            Assert.Equal(16, frame.Width);
            Assert.Equal(255, frame.Alpha[0]);
            Assert.Equal(8000, pack.Audio[0].SampleRate);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
