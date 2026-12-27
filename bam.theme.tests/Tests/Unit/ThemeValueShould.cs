using Bam.DependencyInjection;
using Bam.Test;

namespace Bam.Theme.Tests.Unit;

[UnitTestMenu("ThemeValue Should", Selector = "tvs")]
public class ThemeValueShould : UnitTestMenuContainer
{
    public ThemeValueShould(ServiceRegistry serviceRegistry) : base(serviceRegistry) { }

    [UnitTest]
    public void AcceptOrdinaryCssValues()
    {
        When.A<List<string?>>("checks colours, lengths, fonts and functions",
            () => new List<string?> { null, "", "#0a5d2e", "0.5rem", "rgb(10, 93, 46)", "\"Segoe UI\", sans-serif", "'Inter', sans-serif", "var(--accent)", "calc(100% - (2 * 1rem))", "'a ( [ b'", "\"Bang! Sans\", sans-serif", "'image-set(x)'" },
            (values) => new ValuesOutcome(values.Select(value => ThemeValue.FindProblem(value)).ToList()))
            .TheTest
            .ShouldPass<ValuesOutcome>((because, outcome) =>
            {
                because.ItsTrue($"every ordinary value passes ({string.Join(" | ", outcome.Problems)})", outcome.Problems.All(problem => problem is null));
                because.ItsTrue("IsSingleValue agrees", ThemeValue.IsSingleValue("#fff") && !ThemeValue.IsSingleValue("red;"));
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void RefuseAValueThatEndsItsDeclaration()
    {
        When.A<List<string?>>("checks values carrying a declaration end, a brace, markup, a backslash or a control character",
            () => new List<string?> { "red; background: blue", "red}", "{red", "</style>", "red>", "\\65 xpression", "red\nblue", "red\u0000" },
            (values) => new ValuesOutcome(values.Select(value => ThemeValue.FindProblem(value)).ToList()))
            .TheTest
            .ShouldPass<ValuesOutcome>((because, outcome) =>
            {
                because.ItsTrue("';' is refused", outcome.Problems[0] == "it contains ';'");
                because.ItsTrue("'}' is refused", outcome.Problems[1] == "it contains '}'");
                because.ItsTrue("'{' is refused", outcome.Problems[2] == "it contains '{'");
                because.ItsTrue("'<' is refused", outcome.Problems[3] == "it contains '<'");
                because.ItsTrue("'>' is refused", outcome.Problems[4] == "it contains '>'");
                because.ItsTrue("a backslash is refused", outcome.Problems[5] == "it contains '\\'");
                because.ItsTrue("a new line is refused", outcome.Problems[6] == "it contains a control character");
                because.ItsTrue("a NUL is refused", outcome.Problems[7] == "it contains a control character");
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void RefuseUrl()
    {
        When.A<List<string?>>("checks values that would load a resource",
            () => new List<string?> { "url(https://evil.example/x)", "URL(x)", "Url(x)", "url(\"https://evil.example/x.png\")", "var(--x, url('x.png'))" },
            (values) => new ValuesOutcome(values.Select(value => ThemeValue.FindProblem(value)).ToList()))
            .TheTest
            .ShouldPass<ValuesOutcome>((because, outcome) =>
            {
                because.ItsTrue($"url( is refused in any letter case ({string.Join(" | ", outcome.Problems)})", outcome.Problems.All(problem => problem == "it contains url("));
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void AcceptEveryAllowedFunctionInAnyLetterCase()
    {
        When.A<List<string?>>("checks a value calling each allowed function",
            () => new List<string?>
            {
                "rgb(1, 2, 3)", "RGBA(1, 2, 3, 0.5)", "hsl(120 50% 50%)", "Hsla(120, 50%, 50%, 0.5)", "hwb(120 10% 10%)", "lab(50% 40 59)",
                "lch(50% 70 60)", "oklab(0.6 0.1 0.1)", "OKLCH(70% 0.1 200)", "color(display-p3 1 0 0)", "color-mix(in srgb, red 50%, blue)",
                "light-dark(#fff, #000)", "var(--accent, #2457c5)", "calc(1rem + 2px)", "min(1rem, 2vw)", "max(1rem, 2vw)", "clamp(1rem, 2vw, 2rem)",
            },
            (values) => new ValuesOutcome(values.Select(value => ThemeValue.FindProblem(value)).ToList()))
            .TheTest
            .ShouldPass<ValuesOutcome>((because, outcome) =>
            {
                because.ItsTrue($"every allowed function passes ({string.Join(" | ", outcome.Problems)})", outcome.Problems.All(problem => problem is null));
                because.ItsTrue("the list holds exactly the seventeen functions", ThemeValue.AllowedFunctions.Count == 17);
                because.ItsTrue("the list can't be added to from code", ThemeValue.AllowedFunctions is ICollection<string> collection && collection.IsReadOnly);
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void RefuseImageSetWithAQuotedAddress()
    {
        RefuseFunction("image-set", "image-set(\"https://evil.example/x.png\" 1x)", "IMAGE-SET(\"x.png\" 1x)");
    }

    [UnitTest]
    public void RefuseWebkitImageSetWithAQuotedAddress()
    {
        RefuseFunction("-webkit-image-set", "-webkit-image-set(\"https://evil.example/x.png\" 1x)", "-WebKit-Image-Set('x.png' 1x)");
    }

    [UnitTest]
    public void RefuseImageWithAQuotedAddress()
    {
        RefuseFunction("image", "image(\"https://evil.example/x.png\")", "Image('x.png')");
    }

    [UnitTest]
    public void RefuseCrossFadeWithAQuotedAddress()
    {
        RefuseFunction("cross-fade", "cross-fade(\"https://evil.example/x.png\", red)", "CROSS-FADE('x.png' 50%, red)");
    }

    [UnitTest]
    public void RefuseSrcWithAQuotedAddress()
    {
        RefuseFunction("src", "src(\"https://evil.example/x.png\")", "SRC('x.png')");
    }

    [UnitTest]
    public void RefuseAnyOtherFunction()
    {
        When.A<List<string?>>("checks values calling functions that aren't on the list, alone or inside an allowed one",
            () => new List<string?> { "expression(alert(1))", "attr(data-x)", "env(safe-area-inset-top)", "var(--x, image-set(\"x.png\" 1x))", "calc(1px + element(#x))", "ımage-set(\"x.png\" 1x)" },
            (values) => new ValuesOutcome(values.Select(value => ThemeValue.FindProblem(value)).ToList()))
            .TheTest
            .ShouldPass<ValuesOutcome>((because, outcome) =>
            {
                because.ItsTrue($"expression( is refused ({outcome.Problems[0]})", outcome.Problems[0] == "it calls expression(, which isn't an allowed function");
                because.ItsTrue("attr( is refused", outcome.Problems[1] == "it calls attr(, which isn't an allowed function");
                because.ItsTrue("env( is refused", outcome.Problems[2] == "it calls env(, which isn't an allowed function");
                because.ItsTrue("an unlisted function inside var( is refused", outcome.Problems[3] == "it calls image-set(, which isn't an allowed function");
                because.ItsTrue("an unlisted function inside calc( is refused", outcome.Problems[4] == "it calls element(, which isn't an allowed function");
                because.ItsTrue($"a name with a look-alike letter is refused as unknown ({outcome.Problems[5]})", outcome.Problems[5] is not null && outcome.Problems[5]!.StartsWith("it calls ", StringComparison.Ordinal));
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void RefuseImportant()
    {
        When.A<List<string?>>("checks values carrying a flag",
            () => new List<string?> { "red !important", "red!important", "#fff !IMPORTANT", "!" },
            (values) => new ValuesOutcome(values.Select(value => ThemeValue.FindProblem(value)).ToList()))
            .TheTest
            .ShouldPass<ValuesOutcome>((because, outcome) =>
            {
                because.ItsTrue($"'!' outside quotes is refused ({string.Join(" | ", outcome.Problems)})", outcome.Problems.All(problem => problem == "it contains '!'"));
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void RefuseCommentMarks()
    {
        When.A<List<string?>>("checks values that open or close a comment",
            () => new List<string?> { "red /* rest", "red */", "/**/red" },
            (values) => new ValuesOutcome(values.Select(value => ThemeValue.FindProblem(value)).ToList()))
            .TheTest
            .ShouldPass<ValuesOutcome>((because, outcome) =>
            {
                because.ItsTrue("an opening comment mark is refused", outcome.Problems[0] == "it contains a comment mark");
                because.ItsTrue("a closing comment mark is refused", outcome.Problems[1] == "it contains a comment mark");
                because.ItsTrue("an empty comment is refused", outcome.Problems[2] == "it contains a comment mark");
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void RefuseUnbalancedQuotes()
    {
        When.A<List<string?>>("checks values that leave a quote open",
            () => new List<string?> { "\"Segoe UI, sans-serif", "'Inter", "\"a' b", "'a\" b" },
            (values) => new ValuesOutcome(values.Select(value => ThemeValue.FindProblem(value)).ToList()))
            .TheTest
            .ShouldPass<ValuesOutcome>((because, outcome) =>
            {
                because.ItsTrue($"an open quote of either kind is refused ({string.Join(" | ", outcome.Problems)})", outcome.Problems.All(problem => problem == "its quotes are unbalanced"));
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void RefuseUnbalancedBrackets()
    {
        When.A<List<string?>>("checks values that leave a bracket open, close one never opened, or close in the wrong order",
            () => new List<string?> { "rgb(1, 2, 3", "rgb 1, 2, 3)", "[a", "a]", "(a]", "([a)]", ")(" },
            (values) => new ValuesOutcome(values.Select(value => ThemeValue.FindProblem(value)).ToList()))
            .TheTest
            .ShouldPass<ValuesOutcome>((because, outcome) =>
            {
                because.ItsTrue($"every unbalanced bracket is refused ({string.Join(" | ", outcome.Problems)})", outcome.Problems.All(problem => problem == "its brackets are unbalanced"));
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void NameTheValueItRefuses()
    {
        When.A<CheckOutcome>("checks a named value",
            () => new CheckOutcome(Message("AccountTheme", "Primary", "red; x: y"), Message("AccountTheme", "Primary", null), Message("AccountTheme", "Primary", "#0a5")),
            (outcome) => outcome)
            .TheTest
            .ShouldPass<CheckOutcome>((because, outcome) =>
            {
                because.ItsTrue($"the message names owner and property ({outcome.Refused})", outcome.Refused == "AccountTheme.Primary must be a single CSS value: it contains ';'.");
                because.ItsTrue("a null value passes", outcome.Null.Length == 0);
                because.ItsTrue("a good value passes", outcome.Good.Length == 0);
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    private void RefuseFunction(string function, string value, string otherCase)
    {
        When.A<List<string?>>($"checks {function}( with a quoted address",
            () => new List<string?> { value, otherCase },
            (values) => new ValuesOutcome(values.Select(candidate => ThemeValue.FindProblem(candidate)).ToList()))
            .TheTest
            .ShouldPass<ValuesOutcome>((because, outcome) =>
            {
                because.ItsTrue($"{function}( with a quoted address is refused ({outcome.Problems[0]})", outcome.Problems[0] == $"it calls {function}(, which isn't an allowed function");
                because.ItsTrue($"{function}( is refused in any letter case ({outcome.Problems[1]})", outcome.Problems[1] is not null && outcome.Problems[1]!.EndsWith(", which isn't an allowed function", StringComparison.Ordinal));
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    private static string Message(string owner, string name, string? value)
    {
        try
        {
            ThemeValue.Check(owner, name, value);
            return string.Empty;
        }
        catch (InvalidOperationException exception)
        {
            return exception.Message;
        }
    }

    private sealed record ValuesOutcome(List<string?> Problems);

    private sealed record CheckOutcome(string Refused, string Null, string Good);
}
