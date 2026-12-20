using System.Text.Json.Nodes;
using Xunit;

namespace Dictation.Tests;

public class ControllerTests
{
    sealed class FakeKeyboard : IKeyboard
    {
        public int Presses;
        public void ToggleVoiceTyping() => Presses++;
    }

    /// <summary>Uhr und Wartezeiten, die der Test selbst weiterschaltet.</summary>
    sealed class FakeTime
    {
        public DateTime Now = new(2026, 1, 1);
        public readonly List<TimeSpan> Waits = new();
        TaskCompletionSource? _pending;
        CancellationToken _token;

        public Task Delay(TimeSpan t, CancellationToken token)
        {
            Waits.Add(t);
            _token = token;
            _pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            token.Register(() => _pending.TrySetCanceled(token));
            return _pending.Task;
        }

        /// <summary>Wartezeit ablaufen lassen.</summary>
        public void Elapse() => _pending?.TrySetResult();
        public bool Cancelled => _token.IsCancellationRequested;
    }

    static (DictationController c, FakeKeyboard kb, FakeTime time) Make()
    {
        var kb = new FakeKeyboard();
        var time = new FakeTime();
        return (new DictationController(kb, time.Delay, () => time.Now), kb, time);
    }

    static readonly DictationSettings Hold = new(DictationMode.Hold, 600, "");
    static readonly DictationSettings Toggle = new(DictationMode.Toggle, 600, "");

    static async Task WaitFor(Func<bool> cond)
    {
        for (int i = 0; i < 200 && !cond(); i++) await Task.Delay(5);
        Assert.True(cond());
    }

    [Fact]
    public async Task Hold_starts_on_press_and_stops_after_release_delay()
    {
        var (c, kb, time) = Make();
        await c.Press(Hold);
        Assert.Equal(1, kb.Presses);
        Assert.True(c.Listening);

        time.Now += TimeSpan.FromSeconds(3);
        var stop = c.Release(Hold);
        await WaitFor(() => time.Waits.Count == 1);
        Assert.Equal(TimeSpan.FromMilliseconds(600), time.Waits[0]);
        Assert.True(c.Listening);            // Nachlauf: hört noch zu
        Assert.Equal(1, kb.Presses);

        time.Elapse();
        await stop;
        Assert.Equal(2, kb.Presses);
        Assert.False(c.Listening);
    }

    [Fact]
    public async Task Short_tap_keeps_dictation_open_for_the_minimum_time()
    {
        var (c, kb, time) = Make();
        await c.Press(Hold with { AfterMs = 0 });
        time.Now += TimeSpan.FromMilliseconds(100);
        var stop = c.Release(Hold with { AfterMs = 0 });
        await WaitFor(() => time.Waits.Count == 1);
        Assert.Equal(DictationController.MinOpen - TimeSpan.FromMilliseconds(100), time.Waits[0]);
        time.Elapse();
        await stop;
        Assert.Equal(2, kb.Presses);
    }

    [Fact]
    public async Task Pressing_again_during_the_delay_keeps_listening()
    {
        var (c, kb, time) = Make();
        await c.Press(Hold);
        time.Now += TimeSpan.FromSeconds(2);
        var stop = c.Release(Hold);
        await WaitFor(() => time.Waits.Count == 1);

        await c.Press(Hold);                 // wieder gedrückt, bevor der Nachlauf vorbei ist
        await stop;
        Assert.True(time.Cancelled);
        Assert.True(c.Listening);
        Assert.Equal(1, kb.Presses);         // kein zweites Win+H

        var stop2 = c.Release(Hold);
        await WaitFor(() => time.Waits.Count == 2);
        time.Elapse();
        await stop2;
        Assert.Equal(2, kb.Presses);
        Assert.False(c.Listening);
    }

    [Fact]
    public async Task Toggle_starts_and_stops_on_press_and_ignores_release()
    {
        var (c, kb, time) = Make();
        await c.Press(Toggle);
        await c.Release(Toggle);
        Assert.True(c.Listening);
        Assert.Equal(1, kb.Presses);

        time.Now += TimeSpan.FromSeconds(5);
        await c.Press(Toggle);               // nach der Mindestzeit: sofort aus, ohne Warten
        await c.Release(Toggle);
        Assert.Empty(time.Waits);
        Assert.False(c.Listening);
        Assert.Equal(2, kb.Presses);
    }

    [Fact]
    public async Task Release_without_press_does_nothing()
    {
        var (c, kb, _) = Make();
        await c.Release(Hold);
        Assert.Equal(0, kb.Presses);
        Assert.False(c.Listening);
    }

    [Fact]
    public async Task StopNow_ends_a_running_dictation()
    {
        var (c, kb, _) = Make();
        await c.Press(Hold);
        c.StopNow();
        Assert.False(c.Listening);
        Assert.Equal(2, kb.Presses);
        c.StopNow();
        Assert.Equal(2, kb.Presses);
    }

    [Fact]
    public async Task Changed_is_reported()
    {
        var (c, _, time) = Make();
        int changes = 0;
        c.Changed += () => changes++;
        await c.Press(Hold);
        time.Now += TimeSpan.FromSeconds(2);
        var stop = c.Release(Hold);
        await WaitFor(() => time.Waits.Count == 1);
        time.Elapse();
        await stop;
        Assert.Equal(2, changes);
    }

    [Fact]
    public void Settings_are_parsed_with_defaults_and_limits()
    {
        var d = DictationSettings.Parse(null);
        Assert.Equal(DictationMode.Hold, d.Mode);
        Assert.Equal(DictationSettings.DefaultAfterMs, d.AfterMs);
        Assert.Equal("Diktieren", d.Caption);

        var s = DictationSettings.Parse(JsonNode.Parse("""{"mode":"toggle","afterMs":99999,"label":" Notiz "}""")!.AsObject());
        Assert.Equal(DictationMode.Toggle, s.Mode);
        Assert.Equal(DictationSettings.MaxAfterMs, s.AfterMs);
        Assert.Equal("Diktieren", s.Caption);   // „label“ wird nicht mehr verwendet
        Assert.Equal("Mail", (s with { Title = "Mail" }).Caption);

        Assert.Equal(1200, DictationSettings.Parse(JsonNode.Parse("""{"afterMs":"1200"}""")!.AsObject()).AfterMs);
    }

    [Fact]
    public async Task View_shows_state()
    {
        var (c, _, _) = Make();
        Assert.Equal(new KeyView(false, "Diktieren", "halten"), c.View(Hold));
        Assert.Equal("", c.View(Toggle).Status);
        await c.Press(Hold);
        Assert.Equal(new KeyView(true, "Diktieren", "An"), c.View(Hold));
    }
}
