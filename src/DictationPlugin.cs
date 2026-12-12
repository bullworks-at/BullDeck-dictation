using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;

namespace Dictation;

/// <summary>
/// Plugin im Stream-Deck/OpenDeck-Format für BullDeck: Taste gedrückt halten → Windows-Diktieren (Win+H) läuft,
/// der erkannte Text erscheint dort, wo gerade der Cursor steht. Loslassen beendet das Diktieren.
///
/// Start: Dictation.exe -port P -pluginUUID U -registerEvent registerPlugin -info {...}
///        Dictation.exe test   → nach 3 s für 5 s diktieren (zum Ausprobieren, z. B. im Editor)
/// </summary>
public static class DictationPlugin
{
    public const string ActionUuid = "com.github.bullworks-at.dictation.dictate";

    sealed class Ctx
    {
        public JsonObject Settings = new();
        /// <summary>Anzeigetext der Taste (titleParametersDidChange).</summary>
        public string Title = "";
        public string? Image;
    }

    static readonly Dictionary<string, Ctx> Contexts = new();
    static readonly object Lock = new();
    static ClientWebSocket? _ws;
    static readonly SemaphoreSlim SendLock = new(1, 1);
    static DictationController _dictation = null!;

    public static int Main(string[] args)
    {
        if (!OperatingSystem.IsWindows()) { Console.Error.WriteLine("Nur unter Windows."); return 1; }
        var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "bullworks-at", "Dictation");
        Log.ToFile(Path.Combine(dataDir, "dictation.log"));
        _dictation = new DictationController(new Keyboard());
        _dictation.Changed += UpdateAll;

        if (args.Length > 0 && args[0] == "test") return SelfTest();

        string Arg(string n) { int i = Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : throw new ArgumentException($"{n} fehlt"); }
        var port = int.Parse(Arg("-port"));
        var uuid = Arg("-pluginUUID");
        var reg = Arg("-registerEvent");

        _ws = new ClientWebSocket();
        _ws.ConnectAsync(new Uri($"ws://127.0.0.1:{port}"), default).GetAwaiter().GetResult();
        Send(new JsonObject { ["event"] = reg, ["uuid"] = uuid });
        Log.Info("Diktier-Plugin verbunden");

        var buf = new byte[1 << 16];
        while (_ws.State == WebSocketState.Open)
        {
            var ms = new MemoryStream();
            WebSocketReceiveResult r;
            try
            {
                do { r = _ws.ReceiveAsync(buf, default).GetAwaiter().GetResult(); ms.Write(buf, 0, r.Count); }
                while (!r.EndOfMessage && r.MessageType != WebSocketMessageType.Close);
            }
            catch (WebSocketException) { break; }
            if (r.MessageType == WebSocketMessageType.Close) break;
            try { Handle(JsonNode.Parse(Encoding.UTF8.GetString(ms.ToArray()))!.AsObject()); }
            catch (Exception e) { Log.Error("Nachricht: " + e.Message); }
        }
        // BullDeck wird beendet: nicht im Diktiermodus hängen bleiben
        try { _dictation.StopNow(); } catch (Exception) { }
        return 0;
    }

    static void Send(JsonObject m)
    {
        var ws = _ws;
        if (ws?.State != WebSocketState.Open) return;
        SendLock.Wait();
        try { ws.SendAsync(Encoding.UTF8.GetBytes(m.ToJsonString()), WebSocketMessageType.Text, true, default).GetAwaiter().GetResult(); }
        catch (Exception) { }
        finally { SendLock.Release(); }
    }

    static void Handle(JsonObject m)
    {
        var ev = (string?)m["event"]; var ctx = (string?)m["context"]; var action = (string?)m["action"];
        var settings = m["payload"]?["settings"] as JsonObject;
        switch (ev)
        {
            case "willAppear":
                if (action != ActionUuid) return;
                lock (Lock) Contexts[ctx!] = new Ctx { Settings = (JsonObject?)settings?.DeepClone() ?? new JsonObject() };
                UpdateKey(ctx!);
                break;
            case "willDisappear":
                lock (Lock) Contexts.Remove(ctx!);
                break;
            case "didReceiveSettings":
                lock (Lock) if (Contexts.TryGetValue(ctx!, out var c)) c.Settings = (JsonObject?)settings?.DeepClone() ?? new JsonObject();
                UpdateKey(ctx!);
                break;
            case "titleParametersDidChange":
                lock (Lock) if (Contexts.TryGetValue(ctx!, out var tc)) tc.Title = (string?)m["payload"]?["title"] ?? "";
                UpdateKey(ctx!);
                break;
            case "keyDown":
                Run(ctx!, s => _dictation.Press(s), "Drücken");
                break;
            case "keyUp":
                Run(ctx!, s => _dictation.Release(s), "Loslassen");
                break;
        }
    }

    static bool Snapshot(string ctx, out DictationSettings s)
    {
        lock (Lock)
        {
            if (!Contexts.TryGetValue(ctx, out var c)) { s = DictationSettings.Parse(null); return false; }
            s = DictationSettings.Parse(c.Settings) with { Title = c.Title };
            return true;
        }
    }

    static void Run(string ctx, Func<DictationSettings, Task> what, string name)
    {
        if (!Snapshot(ctx, out var s)) return;
        Task task;
        try { task = what(s); }
        catch (Exception e) { Fail(ctx, name, e); return; }
        task.ContinueWith(t => Fail(ctx, name, t.Exception!.GetBaseException()), TaskContinuationOptions.OnlyOnFaulted);
    }

    static void Fail(string ctx, string name, Exception e)
    {
        Log.Error($"{name}: {e.Message}");
        Send(new JsonObject { ["event"] = "showAlert", ["context"] = ctx });
    }

    /// <summary>Bild nur senden, wenn es sich geändert hat.</summary>
    static void UpdateKey(string ctx)
    {
        if (!Snapshot(ctx, out var s)) return;
        var img = KeyImages.DataUrl(_dictation.View(s));
        lock (Lock) { if (!Contexts.TryGetValue(ctx, out var c) || c.Image == img) return; c.Image = img; }
        Send(new JsonObject { ["event"] = "setImage", ["context"] = ctx, ["payload"] = new JsonObject { ["image"] = img, ["target"] = 0 } });
    }

    static void UpdateAll()
    {
        List<string> all;
        lock (Lock) all = Contexts.Keys.ToList();
        foreach (var c in all) UpdateKey(c);
    }

    // ------------------------------------------------------------------ Ausprobieren ohne BullDeck

    static int SelfTest()
    {
        Console.WriteLine("Klicke in ein Textfeld (z. B. im Editor). In 3 Sekunden startet das Diktieren für 5 Sekunden ...");
        Thread.Sleep(3000);
        var s = DictationSettings.Parse(null);
        _dictation.Press(s).GetAwaiter().GetResult();
        Console.WriteLine("Jetzt sprechen ...");
        Thread.Sleep(5000);
        _dictation.Release(s).GetAwaiter().GetResult();
        Console.WriteLine(_dictation.Listening ? "Diktieren läuft noch – bitte prüfen." : "Diktieren beendet.");
        return 0;
    }
}
