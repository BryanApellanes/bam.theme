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
            () => new List<string?> { null, "", "#0a5d2e", "0.5rem", "rgb(10, 93, 46)", "\"Segoe UI\", sans-serif", "'Inter', sans-serif", "var(--accent)", "calc(100% - (2 * 1rem))", "'a ( [ b'" },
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
            () => new List<string?> { "url(https://evil.example/x)", "URL(x)", "Url(x)", "image-set(url(x) 1x)" },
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
