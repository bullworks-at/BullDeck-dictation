using System.Text.Json.Nodes;

namespace Dictation;

/// <summary>Wie die Taste wirkt.</summary>
public enum DictationMode
{
    /// <summary>Diktieren, solange die Taste gedrückt ist.</summary>
    Hold,
    /// <summary>Drücken startet, nochmal drücken beendet.</summary>
    Toggle,
}

/// <summary>Einstellungen einer Taste (aus dem Property Inspector) und ihr Anzeigetext.</summary>
public sealed record DictationSettings(DictationMode Mode, int AfterMs, string Label, string Title = "")
{
    public const int DefaultAfterMs = 600;
    public const int MaxAfterMs = 5000;

    public static DictationSettings Parse(JsonObject? s)
    {
        var mode = (string?)s?["mode"] == "toggle" ? DictationMode.Toggle : DictationMode.Hold;
        int after = DefaultAfterMs;
        try
        {
            var n = s?["afterMs"];
            if (n is JsonValue v)
                after = v.TryGetValue<int>(out var i) ? i
                    : int.TryParse(v.ToString(), out var j) ? j : DefaultAfterMs;
        }
        catch (Exception) { }
        var label = ((string?)s?["label"] ?? "").Trim();
        return new DictationSettings(mode, Math.Clamp(after, 0, MaxAfterMs), label);
    }

    /// <summary>Beschriftung der Taste: Anzeigetext aus BullDeck vor eigener Beschriftung vor „Diktieren“.</summary>
    public string Caption => Title.Trim().Length > 0 ? Title.Trim() : "Diktieren";   // „Label“ (frühere Beschriftung oben) wird nicht mehr verwendet
}

/// <summary>Was die Taste zeigt.</summary>
public sealed record KeyView(bool Listening, string Caption, string Status);

/// <summary>Schaltet das Diktieren von Windows (Win+H) ein und aus.</summary>
public interface IKeyboard
{
    void ToggleVoiceTyping();
}

/// <summary>
/// Logik der Diktiertaste. Windows kennt nur „Win+H“ zum Umschalten – ob das Diktieren läuft, merkt sich
/// der Controller selbst. Beim Loslassen wird kurz gewartet (Nachlauf), damit die letzten Worte noch
/// erkannt und eingefügt werden. Zwischen Ein- und Ausschalten liegt immer eine Mindestzeit,
/// sonst übersieht Windows das zweite Win+H, solange das Diktierfenster noch aufgeht.
/// </summary>
public sealed class DictationController
{
    /// <summary>So lange braucht das Diktierfenster mindestens, bis es ein zweites Win+H annimmt.</summary>
    public static readonly TimeSpan MinOpen = TimeSpan.FromMilliseconds(800);

    readonly IKeyboard _keyboard;
    readonly Func<TimeSpan, CancellationToken, Task> _delay;
    readonly Func<DateTime> _now;
    readonly object _lock = new();
    bool _listening;
    DateTime _openedAt;
    CancellationTokenSource? _stopping;

    public DictationController(IKeyboard keyboard, Func<TimeSpan, CancellationToken, Task>? delay = null, Func<DateTime>? now = null)
    {
        _keyboard = keyboard;
        _delay = delay ?? Task.Delay;
        _now = now ?? (() => DateTime.UtcNow);
    }

    /// <summary>Läuft das Diktieren gerade (auch während des Nachlaufs)?</summary>
    public bool Listening { get { lock (_lock) return _listening; } }

    /// <summary>Wird gemeldet, wenn sich <see cref="Listening"/> geändert hat.</summary>
    public event Action? Changed;

    public KeyView View(DictationSettings s)
    {
        bool on = Listening;
        return new KeyView(on, s.Caption, on ? "An" : s.Mode == DictationMode.Hold ? "halten" : "");
    }

    /// <summary>Taste gedrückt.</summary>
    public Task Press(DictationSettings s)
    {
        lock (_lock)
        {
            if (_listening)
            {
                // Läuft schon: beim Halten (z. B. im Nachlauf wieder gedrückt) weiter zuhören, beim Umschalten beenden
                _stopping?.Cancel(); _stopping = null;
                if (s.Mode == DictationMode.Hold) return Task.CompletedTask;
                return StopLocked(TimeSpan.Zero);
            }
            _keyboard.ToggleVoiceTyping();
            _listening = true;
            _openedAt = _now();
            Log.Info("Diktieren gestartet");
        }
        Changed?.Invoke();
        return Task.CompletedTask;
    }

    /// <summary>Taste losgelassen. Beim Halten wird nach dem Nachlauf beendet.</summary>
    public Task Release(DictationSettings s)
    {
        if (s.Mode != DictationMode.Hold) return Task.CompletedTask;
        lock (_lock)
        {
            if (!_listening || _stopping != null) return Task.CompletedTask;
            return StopLocked(TimeSpan.FromMilliseconds(s.AfterMs));
        }
    }

    /// <summary>Beim Beenden von BullDeck: ein laufendes Diktieren sofort beenden.</summary>
    public void StopNow()
    {
        lock (_lock)
        {
            _stopping?.Cancel(); _stopping = null;
            if (!_listening) return;
            _keyboard.ToggleVoiceTyping();
            _listening = false;
        }
        Changed?.Invoke();
    }

    Task StopLocked(TimeSpan after)
    {
        var rest = MinOpen - (_now() - _openedAt);
        var wait = rest > after ? rest : after;
        var cts = new CancellationTokenSource();
        _stopping = cts;
        return Task.Run(async () =>
        {
            try { if (wait > TimeSpan.Zero) await _delay(wait, cts.Token); }
            catch (OperationCanceledException) { return; }
            lock (_lock)
            {
                if (cts.IsCancellationRequested || _stopping != cts) return;
                _stopping = null;
                _keyboard.ToggleVoiceTyping();
                _listening = false;
                Log.Info("Diktieren beendet");
            }
            Changed?.Invoke();
        });
    }
}
