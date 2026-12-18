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
        for (long now = 1400; now < 2000; now += 100)
            Assert.Equal(Decision.Wait, monitor.Observe(now, 0));
        Assert.Equal(Decision.Wait, monitor.Observe(1999, 0));
        Assert.Equal(retry ? Decision.Pause : Decision.Retry, monitor.Observe(2000, 0));
    }

    [Fact]
    public void SlowOpenDoesNotAddASecondTimeoutBeforeRetry()
    {
        var monitor = new SpeechStartMonitor(0, false);
        // The player spent 800 ms opening the source before the first tick.
        Assert.Equal(Decision.HoldHighlight, monitor.Observe(800, 0));
        Assert.Equal(Decision.Retry, monitor.Observe(1000, 0));
    }

    [Fact]
    public void PreviousSourcePositionDoesNotMaskZeroProgressOnNewSource()
    {
        var monitor = new SpeechStartMonitor(0, false);
        Assert.Equal(Decision.Normal, monitor.Observe(100, 7905));
        Assert.Equal(Decision.Wait, monitor.Observe(200, 0));
        Assert.Equal(Decision.HoldHighlight, monitor.Observe(500, 0));
        Assert.Equal(Decision.Wait, monitor.Observe(1199, 0));
        Assert.Equal(Decision.Retry, monitor.Observe(1200, 0));
    }

    [Fact]
    public void LateStartResumesHighlightAndRestartsDeadline()
    {
        var monitor = new SpeechStartMonitor(0, false);
        Assert.Equal(Decision.HoldHighlight, monitor.Observe(400, 0));
        Assert.Equal(Decision.Sync, monitor.Observe(900, 40));
        Assert.Equal(Decision.Wait, monitor.Observe(1000, 40));
        Assert.Equal(Decision.HoldHighlight, monitor.Observe(1200, 40));
        Assert.Equal(Decision.Sync, monitor.Observe(1800, 280));
    }
}
