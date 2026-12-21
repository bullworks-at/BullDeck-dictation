using System.Xml.Linq;
using Xunit;

namespace Dictation.Tests;

public class KeyImageTests
{
    [Fact]
    public void Idle_key_has_no_background()
    {
        var svg = KeyImages.Svg(new KeyView(false, "Diktieren", "halten"));
        Assert.Equal("svg", XElement.Parse(svg).Name.LocalName);
        Assert.DoesNotContain("<rect width='144'", svg);
        Assert.Contains("halten", svg);
        Assert.DoesNotContain("Diktieren", svg);   // keine Beschriftung oben mehr
    }

    [Fact]
    public void Listening_key_is_red()
    {
        var svg = KeyImages.Svg(new KeyView(true, "Diktieren", "An"));
        XElement.Parse(svg);
        Assert.Contains("fill='#C62828'", svg);
        Assert.Contains(">An<", svg);
    }

    [Fact]
    public void Text_is_escaped_and_shortened()
    {
        var svg = KeyImages.Svg(new KeyView(false, "Diktieren", "A&B <C>"));
        XElement.Parse(svg);
        Assert.Contains("A&amp;B &lt;C&gt;", svg);
        Assert.Equal("Sehr lange B…", KeyImages.Fit("Sehr lange Beschriftung", 13));
    }
}
