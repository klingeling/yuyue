using Xunit;
using Yuyue.Speech;
using Decision = Yuyue.Speech.SpeechStartMonitor.Action;

namespace Yuyue.Tests;

public sealed class SpeechStartMonitorTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StalledSentenceHoldsOnceAndRetriesOnlyOnce(bool retry)
    {
        var monitor = new SpeechStartMonitor(1000, retry);
        Assert.Equal(Decision.Wait, monitor.Observe(1100, 0));
        Assert.Equal(Decision.HoldHighlight, monitor.Observe(1300, 0));
        for (long now = 1400; now < 4000; now += 100)
            Assert.Equal(Decision.Wait, monitor.Observe(now, 0));
        Assert.Equal(retry ? Decision.Pause : Decision.Retry, monitor.Observe(4000, 0));
    }

    [Fact]
    public void PreviousSourcePositionDoesNotMaskZeroProgressOnNewSource()
    {
        var monitor = new SpeechStartMonitor(0, false);
        Assert.Equal(Decision.Normal, monitor.Observe(100, 7905));
        Assert.Equal(Decision.Wait, monitor.Observe(200, 0));
        Assert.Equal(Decision.HoldHighlight, monitor.Observe(500, 0));
        Assert.Equal(Decision.Retry, monitor.Observe(3200, 0));
    }

    [Fact]
    public void LateStartResumesHighlightAndRestartsDeadline()
    {
        var monitor = new SpeechStartMonitor(0, false);
        Assert.Equal(Decision.HoldHighlight, monitor.Observe(400, 0));
        Assert.Equal(Decision.Sync, monitor.Observe(2800, 40));
        Assert.Equal(Decision.Wait, monitor.Observe(3000, 40));
        Assert.Equal(Decision.HoldHighlight, monitor.Observe(3200, 40));
        Assert.Equal(Decision.Sync, monitor.Observe(6100, 280));
    }
}
