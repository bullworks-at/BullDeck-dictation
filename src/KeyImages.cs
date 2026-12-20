using System.Globalization;
using System.Security;
using System.Text;

namespace Dictation;

/// <summary>Tastenbild als SVG (144×144): Beschriftung oben, Symbol, Zustand unten.</summary>
public static class KeyImages
{
    const string Fg = "#FFFFFF", Muted = "#9AA0A8", Accent = "#56B4E9";
    /// <summary>Diktieren läuft: roter Hintergrund wie bei „Mikrofon an“ in Sound Control.</summary>
    const string Live = "#C62828", LiveMuted = "#FFD9D9";

    /// <summary>Symbol im 24er-Raster: Mikrofon und Textzeilen mit Cursor.</summary>
    public static string Icon(string color, string cursor) =>
        $"<rect x='3' y='3' width='6' height='10' rx='3' fill='{color}'/>" +
        $"<path d='M1 10a5 5 0 0 0 10 0M6 15v3.5M3.5 20h5' fill='none' stroke='{color}' stroke-width='1.4' stroke-linecap='round'/>" +
        $"<path d='M13.5 6h8M13.5 10h8M13.5 14h4.5' fill='none' stroke='{color}' stroke-width='1.4' stroke-linecap='round'/>" +
        $"<path d='M20.5 12v5' fill='none' stroke='{cursor}' stroke-width='1.4' stroke-linecap='round'/>";

    public static string Svg(KeyView v)
    {
        var sb = new StringBuilder();
        sb.Append("<svg xmlns='http://www.w3.org/2000/svg' width='144' height='144' viewBox='0 0 144 144'>");
        // Hintergrund nur beim Zuhören; sonst durchsichtig, damit die in BullDeck eingestellte Farbe gilt
        if (v.Listening) sb.Append("<rect width='144' height='144' fill='").Append(Live).Append("'/>");
        string muted = v.Listening ? LiveMuted : Muted;
        // Ohne Statuszeile nur das Symbol: groß wie die Emojis von Teams Control (98 px)
        if (v.Status.Length == 0) sb.Append("<g transform='translate(23 23) scale(4.0833)'>").Append(Icon(Fg, v.Listening ? Fg : Accent)).Append("</g>");
        else sb.Append("<g transform='translate(45.6 20) scale(2.2)'>").Append(Icon(Fg, v.Listening ? Fg : Accent)).Append("</g>");
        if (v.Status.Length > 0)
        {
            // Schrift wie die Prozentzahl bei Sound Control „Lautstärke“: gleiche Größe, Höhe und Stärke
            var status = Fit(v.Status, 11);
            float size = status.Length <= 6 ? 30 : status.Length <= 9 ? 24 : 20;
            sb.Append(Text(status, 72, 112, size, v.Listening ? Fg : muted, "700"));
        }
        sb.Append("</svg>");
        return sb.ToString();
    }

    public static string DataUrl(KeyView v) => "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(Svg(v)));

    static string Text(string s, float x, float y, float size, string color, string weight) =>
        $"<text x='{F(x)}' y='{F(y)}' font-family='Segoe UI, Arial, sans-serif' font-size='{F(size)}' font-weight='{weight}' fill='{color}' text-anchor='middle'>{SecurityElement.Escape(s)}</text>";

    static string F(float f) => f.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Zu lange Texte kürzen.</summary>
    public static string Fit(string s, int max) => s.Length <= max ? s : s[..(max - 1)].TrimEnd() + "…";
}
