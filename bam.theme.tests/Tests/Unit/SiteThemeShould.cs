using Bam.DependencyInjection;
using Bam.Test;

namespace Bam.Theme.Tests.Unit;

[UnitTestMenu("SiteTheme Should", Selector = "sts")]
public class SiteThemeShould : UnitTestMenuContainer
{
    public SiteThemeShould(ServiceRegistry serviceRegistry) : base(serviceRegistry) { }

    [UnitTest]
    public void UseOneSetInBothModes()
    {
        When.A<SiteTheme>("has only a light set, or only a dark set",
            () => new SiteTheme { Light = new ThemeColors { Background = "#ffffff", Foreground = "#1d1d1f", Muted = "#5f6368", Card = "#f4f4f4", Accent = " #0a5d2e " } },
            (lightOnly) =>
            {
                SiteTheme darkOnly = new SiteTheme { Dark = new ThemeColors { Background = "#000000", Foreground = "#ececee", Muted = "#a3a6ad", Card = "#1b1d22" } };
                SiteTheme emptyDark = new SiteTheme { Light = new ThemeColors { Accent = "teal" }, Dark = new ThemeColors() };
                return new CssOutcome(lightOnly.ToCss(), darkOnly.ToCss(), emptyDark.ToCss());
            })
            .TheTest
            .ShouldPass<CssOutcome>((because, outcome) =>
            {
                because.ItsTrue($"a complete light set is used in both modes, trimmed ({outcome.First})",
                    outcome.First == ":root{--bg:#ffffff;--fg:#1d1d1f;--muted:#5f6368;--accent:#0a5d2e;--card:#f4f4f4;}\n@media (prefers-color-scheme: dark){:root{--bg:#ffffff;--fg:#1d1d1f;--muted:#5f6368;--accent:#0a5d2e;--card:#f4f4f4;}}\n");
                because.ItsTrue($"a complete dark set is used in both modes ({outcome.Second})",
                    outcome.Second == ":root{--bg:#000000;--fg:#ececee;--muted:#a3a6ad;--card:#1b1d22;}\n@media (prefers-color-scheme: dark){:root{--bg:#000000;--fg:#ececee;--muted:#a3a6ad;--card:#1b1d22;}}\n");
                because.ItsTrue($"an accent-only set passes, and an empty set counts as no set ({outcome.Third})",
                    outcome.Third == ":root{--accent:teal;}\n@media (prefers-color-scheme: dark){:root{--accent:teal;}}\n");
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void RefuseASetMissingTextOrSurfaceColours()
    {
        When.A<List<string>>("validates sets, alone or in pairs, giving some but not all of Background, Foreground, Muted and Card",
            () => new List<string>(),
            (problems) =>
            {
                problems.Add(Problem(new SiteTheme { Light = new ThemeColors { Background = "#ffffff", Accent = "#0a5d2e" } }));
                problems.Add(Problem(new SiteTheme { Dark = new ThemeColors { Background = "#000000" } }));
                problems.Add(Problem(new SiteTheme { Light = new ThemeColors { Background = "#ffffff", Foreground = "#111111", Muted = "#555555" } }));
                problems.Add(Problem(new SiteTheme { Dark = new ThemeColors { Foreground = "#eeeeee", Card = "  " }, Light = new ThemeColors() }));
                problems.Add(Problem(new SiteTheme { Light = new ThemeColors { Background = "#ffffff", Foreground = "#111111", Muted = "#555555", Card = "#f4f4f4" } }));
                problems.Add(Problem(new SiteTheme { Dark = new ThemeColors { Background = "#000000", Foreground = "#eeeeee", Muted = "#aaaaaa", Card = "#1b1d22", Live = "#5fd38a" } }));
                problems.Add(Problem(new SiteTheme { Light = new ThemeColors { Background = "#ffffff", Foreground = "#111111", Muted = "#555555" }, Dark = new ThemeColors { Background = "#000000", Foreground = "#eeeeee", Muted = "#aaaaaa", Card = "#1b1d22" } }));
                problems.Add(Problem(new SiteTheme { Light = new ThemeColors { Accent = "#2457c5" }, Dark = new ThemeColors { Accent = "#7ea6ff", Background = "#000000" } }));
                problems.Add(Problem(new SiteTheme { Light = new ThemeColors { Accent = "#2457c5" }, Dark = new ThemeColors { Accent = "#7ea6ff", Background = "#000000", Foreground = "#eeeeee", Muted = "#aaaaaa", Card = "#1b1d22" } }));
                problems.Add(Problem(new SiteTheme { Light = new ThemeColors { Accent = "#2457c5" }, Dark = new ThemeColors { Accent = "#7ea6ff" } }));
                return problems;
            })
            .TheTest
            .ShouldPass<List<string>>((because, problems) =>
            {
                because.ItsTrue($"a lone light set with a background and no text colour is refused by name ({problems[0]})", problems[0] == "SiteTheme.Light.Foreground is required because SiteTheme.Light.Background is set: a colour set gives all of Background, Foreground, Muted and Card, or none of them.");
                because.ItsTrue($"a lone dark set with only a background is refused by name ({problems[1]})", problems[1] == "SiteTheme.Dark.Foreground is required because SiteTheme.Dark.Background is set: a colour set gives all of Background, Foreground, Muted and Card, or none of them.");
                because.ItsTrue($"a lone light set without a card colour is refused by name ({problems[2]})", problems[2].StartsWith("SiteTheme.Light.Card is required ", StringComparison.Ordinal));
                because.ItsTrue($"a blank value counts as missing in a lone dark set ({problems[3]})", problems[3].StartsWith("SiteTheme.Dark.Background is required because SiteTheme.Dark.Foreground is set", StringComparison.Ordinal));
                because.ItsTrue($"a complete lone light set passes ({problems[4]})", problems[4].Length == 0);
                because.ItsTrue($"a complete lone dark set passes ({problems[5]})", problems[5].Length == 0);
                because.ItsTrue($"a partial light set beside a complete dark set is refused by name ({problems[6]})", problems[6].StartsWith("SiteTheme.Light.Card is required because SiteTheme.Light.Background is set", StringComparison.Ordinal));
                because.ItsTrue($"a partial dark set beside an accent-only light set is refused by name ({problems[7]})", problems[7].StartsWith("SiteTheme.Dark.Foreground is required because SiteTheme.Dark.Background is set", StringComparison.Ordinal));
                because.ItsTrue($"an accent-only light set beside a complete dark set passes ({problems[8]})", problems[8].Length == 0);
                because.ItsTrue($"two accent-only sets pass ({problems[9]})", problems[9].Length == 0);
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void WriteEachSetForItsMode()
    {
        When.A<SiteTheme>("has a font, a radius, and a light and a dark set",
            () => new SiteTheme
            {
                Logo = "/logo.svg",
                Font = "\"Segoe UI\", sans-serif",
                Radius = "0.5rem",
                Light = new ThemeColors { Background = "#fbfaf7", Foreground = "#1d1d1f", Muted = "#5f6368", Accent = "#2457c5", Card = "#ffffff", Line = "#e4e1da", Live = "#1b7f3b", Waiting = "#8a5a00" },
                Dark = new ThemeColors { Background = "#121316", Foreground = "#ececee", Muted = "#a3a6ad", Accent = "#7ea6ff", Card = "#1b1d22", Line = "#2c2f36", Live = "#5fd38a", Waiting = "#f0b85a" },
            },
            (theme) => new CssOutcome(theme.ToCss(), new SiteTheme().ToCss(), new SiteTheme { Radius = "0", Font = "  " }.ToCss()))
            .TheTest
            .ShouldPass<CssOutcome>((because, outcome) =>
            {
                because.ItsTrue($"font, radius and every light colour go on :root, the dark set in the dark rule, and the logo isn't CSS ({outcome.First})",
                    outcome.First == ":root{--font:\"Segoe UI\", sans-serif;--radius:0.5rem;--bg:#fbfaf7;--fg:#1d1d1f;--muted:#5f6368;--accent:#2457c5;--card:#ffffff;--line:#e4e1da;--live:#1b7f3b;--waiting:#8a5a00;}\n"
                        + "@media (prefers-color-scheme: dark){:root{--bg:#121316;--fg:#ececee;--muted:#a3a6ad;--accent:#7ea6ff;--card:#1b1d22;--line:#2c2f36;--live:#5fd38a;--waiting:#f0b85a;}}\n");
                because.ItsTrue("a theme with nothing set writes nothing", outcome.Second.Length == 0);
                because.ItsTrue($"a blank value is left out and no colour rule is written without colours ({outcome.Third})", outcome.Third == ":root{--radius:0;}\n");
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void GiveTwoBrandsTwoStylesheets()
    {
        When.A<SiteTheme>("is one of two brands' themes",
            () => new SiteTheme { Light = new ThemeColors { Accent = "#2457c5" }, Radius = "1rem" },
            (first) =>
            {
                SiteTheme second = new SiteTheme { Light = new ThemeColors { Accent = "#c52457" }, Radius = "0" };
                return new CssOutcome(first.ToCss(), second.ToCss(), (first with { }).ToCss());
            })
            .TheTest
            .ShouldPass<CssOutcome>((because, outcome) =>
            {
                because.ItsTrue("two themes give two stylesheets", outcome.First != outcome.Second);
                because.ItsTrue("the same theme gives the same stylesheet", outcome.First == outcome.Third);
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void RefuseValuesItCannotUse()
    {
        When.A<List<string>>("validates themes with one unusable value each",
            () => new List<string>(),
            (problems) =>
            {
                problems.Add(Problem(new SiteTheme { Logo = "/logo.svg", Font = "Inter, sans-serif", Radius = "4px", Light = new ThemeColors { Accent = "rgb(1, 2, 3)" } }));
                problems.Add(Problem(new SiteTheme { Logo = "https://cdn.example/logo.png" }));
                problems.Add(Problem(new SiteTheme { Logo = "javascript:alert(1)" }));
                problems.Add(Problem(new SiteTheme { Logo = "//evil.example/logo.png" }));
                problems.Add(Problem(new SiteTheme { Logo = "/\\evil.example/logo.png" }));
                problems.Add(Problem(new SiteTheme { Logo = "/logo.svg\" onerror=\"x" }));
                problems.Add(Problem(new SiteTheme { Font = "Inter; color: red" }));
                problems.Add(Problem(new SiteTheme { Radius = "1rem /*" }));
                problems.Add(Problem(new SiteTheme { Light = new ThemeColors { Card = "url(https://evil.example/x)" } }));
                problems.Add(Problem(new SiteTheme { Dark = new ThemeColors { Accent = "rgb(1, 2, 3" } }));
                problems.Add(Problem(new SiteTheme { Dark = new ThemeColors { Waiting = "'red" } }));
                problems.Add(Problem(new ThemeColors { Line = "red}" }));
                problems.Add(CssProblem(new SiteTheme { Light = new ThemeColors { Background = "red; x: y" } }));
                problems.Add(Problem(new SiteTheme { Logo = "/logo.svg\"onerror=\"x" }));
                problems.Add(Problem(new SiteTheme { Logo = "/a'b.svg" }));
                problems.Add(Problem(new SiteTheme { Logo = "/a<script>.svg" }));
                problems.Add(Problem(new SiteTheme { Light = new ThemeColors { Background = "#fff", Foreground = "#111" }, Dark = new ThemeColors { Background = "#000" } }));
                problems.Add(Problem(new SiteTheme { Light = new ThemeColors { Background = "#fff" }, Dark = new ThemeColors { Background = "#000", Accent = "#7ea6ff" } }));
                problems.Add(Problem(new SiteTheme { Light = new ThemeColors { Accent = "red !important" } }));
                problems.Add(Problem(new SiteTheme { Light = new ThemeColors { Background = "image-set(\"https://evil.example/x.png\" 1x)" } }));
                return problems;
            })
            .TheTest
            .ShouldPass<List<string>>((because, problems) =>
            {
                because.ItsTrue($"a usable theme passes ({problems[0]})", problems[0].Length == 0);
                because.ItsTrue($"an https logo passes ({problems[1]})", problems[1].Length == 0);
                because.ItsTrue("a javascript: logo is refused", problems[2].StartsWith("SiteTheme.Logo ", StringComparison.Ordinal));
                because.ItsTrue("a scheme-relative logo is refused", problems[3].StartsWith("SiteTheme.Logo ", StringComparison.Ordinal));
                because.ItsTrue("a logo a browser would read as another site is refused", problems[4].StartsWith("SiteTheme.Logo ", StringComparison.Ordinal));
                because.ItsTrue("a logo with white space is refused", problems[5].StartsWith("SiteTheme.Logo ", StringComparison.Ordinal));
                because.ItsTrue($"a font that ends its declaration is refused by name ({problems[6]})", problems[6] == "SiteTheme.Font must be a single CSS value: it contains ';'.");
                because.ItsTrue("a radius that opens a comment is refused by name", problems[7] == "SiteTheme.Radius must be a single CSS value: it contains a comment mark.");
                because.ItsTrue("a light colour that loads a resource is refused by name", problems[8] == "SiteTheme.Light.Card must be a single CSS value: it contains url(.");
                because.ItsTrue("a dark colour with an open bracket is refused by name", problems[9] == "SiteTheme.Dark.Accent must be a single CSS value: its brackets are unbalanced.");
                because.ItsTrue("a dark colour with an open quote is refused by name", problems[10] == "SiteTheme.Dark.Waiting must be a single CSS value: its quotes are unbalanced.");
                because.ItsTrue($"a colour set checked on its own is named as such ({problems[11]})", problems[11] == "ThemeColors.Line must be a single CSS value: it contains '}'.");
                because.ItsTrue("ToCss refuses what Validate refuses", problems[12] == "SiteTheme.Light.Background must be a single CSS value: it contains ';'.");
                because.ItsTrue("a logo with a double quote and no white space is refused", problems[13].StartsWith("SiteTheme.Logo ", StringComparison.Ordinal));
                because.ItsTrue("a logo with a single quote is refused", problems[14].StartsWith("SiteTheme.Logo ", StringComparison.Ordinal));
                because.ItsTrue("a logo with angle brackets is refused", problems[15].StartsWith("SiteTheme.Logo ", StringComparison.Ordinal));
                because.ItsTrue($"a dark set leaving out a light colour is refused by name ({problems[16]})", problems[16] == "SiteTheme.Dark.Foreground is required because SiteTheme.Light.Foreground is set: a dark set gives every colour the light set gives.");
                because.ItsTrue($"a partial light set is refused even beside a dark set that covers it ({problems[17]})", problems[17] == "SiteTheme.Light.Foreground is required because SiteTheme.Light.Background is set: a colour set gives all of Background, Foreground, Muted and Card, or none of them.");
                because.ItsTrue("a flag on a colour is refused by name", problems[18] == "SiteTheme.Light.Accent must be a single CSS value: it contains '!'.");
                because.ItsTrue("a colour loading an image by a quoted address is refused by name", problems[19] == "SiteTheme.Light.Background must be a single CSS value: it calls image-set(, which isn't an allowed function.");
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    private static string Problem(SiteTheme theme)
    {
        return Refusal(theme.Validate);
    }

    private static string Problem(ThemeColors colors)
    {
        return Refusal(colors.Validate);
    }

    private static string CssProblem(SiteTheme theme)
    {
        return Refusal(() => theme.ToCss());
    }

    private static string Refusal(Action action)
    {
        try
        {
            action();
            return string.Empty;
        }
        catch (InvalidOperationException exception)
        {
            return exception.Message;
        }
    }

    private sealed record CssOutcome(string First, string Second, string Third);
}
