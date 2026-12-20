using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WormholeDrive.Game.Effects;
using WormholeDrive.Rules;

namespace WormholeDrive.Wiki;

/// <summary>
/// The wiki: the words of wiki.template.html, and in its {{places}} what the mod itself says: every setting with its default, and the
/// prices and parts worked out by the same rules the game runs.
/// </summary>
internal sealed class WikiPage(string version)
{
    private static readonly double[] Widths = [30, 60, 120, 240], GateWidths = [25, 50, 100];
    private static readonly double[] Jumps = [100, 500, 1000, 2000], Links = [500, 1000, 4000];
    private readonly WormholeConfig _rules = new();

    public string Fill(string template)
    {
        JsonObject config = JsonSerializer.SerializeToNode(_rules)!.AsObject(), effects = JsonSerializer.SerializeToNode(new EffectSettings())!.AsObject();
        var places = new Dictionary<string, string>
        {
            ["version"] = version,
            ["drives"] = Drives(),
            ["ship-power"] = Ships($"Power to open a wormhole and keep it open for {_rules.OpenSeconds:0} seconds, in MWh", Jumps, (km, m) => Two(Quote(km, m).TotalKwh / 1000)),
            ["ship-hold"] = Ships("Each extra minute it stays open, in MWh", Jumps[1..], (km, m) => Two(new PowerPrice(_rules).ToHold(km, m, 60) / 1000)),
            ["ship-coolant"] = Ships("Coolant for one jump: ice in tonnes, or below it the litres of hydrogen you can use instead", Jumps[1..], (km, m) => Coolant(Quote(km, m).Ice, Quote(km, m).Hydrogen)),
            ["gate-open"] = Gates("Power to open a gate, in MWh", (km, m) => One(new PowerPrice(_rules).ToOpenGate(km, m) / 1000)),
            ["gate-power"] = Gates("Power to keep it open, in MW", (km, m) => Whole(new PowerPrice(_rules).ToHoldGate(km, m) / 1000)),
            ["gate-coolant"] = Gates("Coolant for every hour: ice in tonnes, or below it the litres of hydrogen you can use instead", GateCoolant),
            ["recipes"] = Parts(),
            ["config"] = Settings(SettingNotes.Config, config, "config-"),
            ["config-contents"] = string.Concat(SettingNotes.Config.Select(g => $"<li><a href=\"#config-{Slug(g.Title)}\">{Html(g.Title)}</a></li>")),
            ["effects"] = Settings(SettingNotes.Effects, effects, "effects-"),
        };
        foreach ((string name, JsonNode? value) in config)
            if (value is JsonValue)
                places.TryAdd(name, value.ToJsonString());
        foreach ((string name, string text) in places)
            template = template.Replace("{{" + name + "}}", text);
        if (template.IndexOf("{{", StringComparison.Ordinal) is >= 0 and var left)
            throw new InvalidOperationException("Nothing fills " + template.Substring(left, Math.Min(40, template.Length - left)));
        return template;
    }

    private JumpQuote Quote(double km, double metres) => JumpQuote.For(_rules, km, metres, 0);

    private string GateCoolant(double km, double metres)
    {
        var core = new CoreHeat(_rules);
        double degrees = 3600 * core.HoldingGate(km) * core.Load(metres);
        return Coolant(degrees * _rules.IcePerDegree, degrees * _rules.HydrogenPerDegree);
    }

    private static string Coolant(double ice, double hydrogen) => $"{ice / 1000:0.0}<br><small>{Math.Round(hydrogen / 100) * 100:N0}</small>";

    private static string Ships(string caption, double[] distances, Func<double, double, string> cell) => Grid(caption, "Wormhole width", distances, Widths, cell);
    private static string Gates(string caption, Func<double, double, string> cell) => Grid(caption, "Gate width", Links, GateWidths, cell);

    private static string Grid(string caption, string across, double[] distances, double[] widths, Func<double, double, string> cell)
    {
        var html = new StringBuilder($"<table class=\"num\"><caption>{Html(caption)}</caption><tr><th scope=\"col\">{across}</th>");
        foreach (double width in widths)
            html.Append($"<th scope=\"col\">{width:0} m</th>");
        html.Append("</tr>");
        foreach (double km in distances)
        {
            html.Append($"<tr><td>{km:N0} km</td>");
            foreach (double width in widths)
                html.Append($"<td>{cell(km, width)}</td>");
            html.Append("</tr>");
        }
        return html.Append("</table>").ToString();
    }

    private string Drives() => $"""
        <table class="pair drives"><tr><th scope="col">Drive</th><th scope="col">Size</th><th scope="col">Reach</th></tr>
        <tr><td>Wormhole Jump Drive</td><td>7.5 m, ship</td><td>{_rules.ShipMaxKm:N0} km, for ships up to {_rules.MaxMouthMetres / _rules.MouthScale:0} m wide</td></tr>
        <tr><td>Wormhole Jump Drive (small)</td><td>2.5 m, ship</td><td>{_rules.SmallMaxKm:N0} km, for ships up to {_rules.SmallMaxShipMetres:0} m wide</td></tr>
        <tr><td>Wormhole Station Drive</td><td>5 m, station</td><td>{_rules.StationMaxKm:N0} km, from one station to another</td></tr></table>
        """;

    private string Parts()
    {
        Recipes all = _rules.Recipes;
        DriveRecipe[] drives = [all.Small, all.Large, all.Station];
        var html = new StringBuilder("<table class=\"num\"><tr><th scope=\"col\">Part</th><th scope=\"col\">Small</th><th scope=\"col\">Large</th><th scope=\"col\">Station</th></tr>");
        foreach (string part in drives.SelectMany(d => d.Needed.Keys.Concat(d.Finishing.Keys)).Distinct())
        {
            html.Append($"<tr><td>{Html(part)}</td>");
            foreach (DriveRecipe drive in drives)
            {
                int needed = drive.Needed.GetValueOrDefault(part), finishing = drive.Finishing.GetValueOrDefault(part);
                html.Append($"<td>{(needed + finishing == 0 ? "" : finishing > 0 ? $"{needed} + {finishing}" : needed)}</td>");
            }
            html.Append("</tr>");
        }
        return html.Append("</table>").ToString();
    }

    private static string Settings(IReadOnlyList<SettingGroup> groups, JsonObject defaults, string prefix)
    {
        var html = new StringBuilder();
        foreach (SettingGroup group in groups)
        {
            html.Append($"<div class=\"group\" id=\"{prefix}{Slug(group.Title)}\"><h3>{Html(group.Title)}</h3><p>{Html(group.About)}</p><dl class=\"settings\">\n");
            foreach (SettingNote note in group.Notes)
                html.Append($"<div class=\"setting\"><dt>{note.Name}<span>{Default(note.Name, defaults[note.Name])}</span></dt><dd>{Html(note.Text)}</dd></div>\n");
            html.Append("</dl></div>\n");
        }
        return html.ToString();
    }

    private static string Default(string name, JsonNode? value) => value switch
    {
        JsonObject => "<a href=\"#parts\">see building costs</a>",
        JsonArray list => Html("[" + string.Join(", ", list.Select(v => v!.ToJsonString())) + "]"),
        _ => Html(value?.ToJsonString() ?? "null"),
    };

    private static string Slug(string title) => string.Join("-", title.ToLowerInvariant().Split([' ', ','], StringSplitOptions.RemoveEmptyEntries));
    private static string Html(string text) => WebUtility.HtmlEncode(text);
    private static string Two(double v) => v.ToString("0.00", CultureInfo.InvariantCulture);
    private static string One(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);
    private static string Whole(double v) => v.ToString("0", CultureInfo.InvariantCulture);
}
