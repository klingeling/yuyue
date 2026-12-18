namespace Yuyue.Speech;

// MediaPlayer.Play() can return before the hardware clock starts. Do not
// repeatedly restart the reader's highlight while the clock is stationary.
internal sealed class SpeechStartMonitor(long startedMs, bool retry)
{
    internal const int TimeoutMs = 1000;
    internal enum Action { Normal, Wait, HoldHighlight, Sync, Retry, Pause }

    private long _lastMovementMs = startedMs;
    private int _positionMs;
    private bool _held;

    internal Action Observe(long nowMs, int positionMs)
    {
        // A newly attached source may briefly report the previous clip's
        // position. Keep watching for a return to zero until MediaEnded.
        if (positionMs >= 250 || positionMs > _positionMs)
        {
            _positionMs = positionMs;
            _lastMovementMs = nowMs;
            bool resume = _held;
            _held = false;
            return resume ? Action.Sync : Action.Normal;
        }
        if (_positionMs >= 250)
        {
            _positionMs = positionMs;
            _lastMovementMs = nowMs;
        }

        long idleMs = nowMs - _lastMovementMs;
        if (idleMs >= TimeoutMs) return retry ? Action.Pause : Action.Retry;
        if (_held || idleMs < 300) return Action.Wait;
        _held = true;
        return Action.HoldHighlight;
    }
}
