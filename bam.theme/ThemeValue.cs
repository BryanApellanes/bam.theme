using System.Collections.Frozen;

namespace Bam.Theme;

/// <summary>
/// The checks every theme value passes before it is written into a stylesheet or a <c>style</c> attribute.  A value
/// must stay one CSS value: it can't end its declaration and start another, open a comment, carry a flag such as
/// <c>!important</c>, call a function outside <see cref="AllowedFunctions"/> (so it can't load a resource, with
/// <c>url(</c>, <c>image-set(</c> or any function browsers add later), or leave a quote or bracket open for the next
/// declaration to fall into.  <c>SiteTheme</c> and the account pages' <c>AccountTheme</c> both use these checks, so
/// there is one copy (bamtk#549).
/// </summary>
/// <remarks>
/// Quotes are allowed (font names such as <c>"Segoe UI"</c> need them), so a value written into a <c>style</c>
/// attribute must still be HTML-encoded there, as Razor does.  These checks keep a value inside its CSS declaration;
/// they don't make it safe in HTML.
/// </remarks>
public static class ThemeValue
{
    /// <summary>
    /// The CSS functions a theme value may call, in any letter case: colour functions, <c>var</c>, and the maths
    /// functions.  None of them loads a resource.  Any other <c>name(</c> outside quotes is refused.
    /// </summary>
    /// <remarks>A frozen set, so no code in the process can add to it.</remarks>
    public static IReadOnlyCollection<string> AllowedFunctions { get; } = new[]
    {
        "rgb", "rgba", "hsl", "hsla", "hwb", "lab", "lch", "oklab", "oklch", "color", "color-mix", "light-dark",
        "var", "calc", "min", "max", "clamp",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Whether <paramref name="value"/> is a single CSS value.  A null value is accepted: it means "leave the
    /// stylesheet's default in place".
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns><c>true</c> when the value passes every check.</returns>
    public static bool IsSingleValue(string? value)
    {
        return FindProblem(value) is null;
    }

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> naming <paramref name="owner"/>.<paramref name="name"/> when
    /// <paramref name="value"/> isn't a single CSS value.  A null value passes.
    /// </summary>
    /// <param name="owner">The type holding the value, for the message (for example <c>AccountTheme</c>).</param>
    /// <param name="name">The property holding the value, for the message (for example <c>Primary</c>).</param>
    /// <param name="value">The value to check.</param>
    /// <exception cref="InvalidOperationException">The value isn't a single CSS value.</exception>
    public static void Check(string owner, string name, string? value)
    {
        string? problem = FindProblem(value);
        if (problem is not null)
        {
            throw new InvalidOperationException($"{owner}.{name} must be a single CSS value: {problem}.");
        }
    }

    /// <summary>
    /// Why <paramref name="value"/> isn't a single CSS value, or null when it is.  A null value is accepted.
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns>A short reason such as <c>it contains ';'</c>, or null.</returns>
    public static string? FindProblem(string? value)
    {
        if (value is null)
        {
            return null;
        }
        foreach (char character in value)
        {
            if (char.IsControl(character))
            {
                return "it contains a control character";
            }
            if (character == ';' || character == '{' || character == '}' || character == '<' || character == '>' || character == '\\')
            {
                return $"it contains '{character}'";
            }
        }
        if (value.Contains("url(", StringComparison.OrdinalIgnoreCase))
        {
            return "it contains url(";
        }
        if (value.Contains("/*", StringComparison.Ordinal) || value.Contains("*/", StringComparison.Ordinal))
        {
            return "it contains a comment mark";
        }
        return FindStructureProblem(value);
    }

    /// <summary>
    /// Walks the value once, reading quoted strings as text.  Outside quotes: no <c>!</c>, every function is on
    /// <see cref="AllowedFunctions"/>, and round and square brackets close in order.  Quotes must close.
    /// </summary>
    private static string? FindStructureProblem(string value)
    {
        Stack<char> open = new Stack<char>();
        char quote = '\0';
        for (int index = 0; index < value.Length; index++)
        {
            char character = value[index];
            if (quote != '\0')
            {
                if (character == quote)
                {
                    quote = '\0';
                }
                continue;
            }
            switch (character)
            {
                case '"':
                case '\'':
                    quote = character;
                    break;
                case '!':
                    return "it contains '!'";
                case '(':
                    string function = FunctionNameBefore(value, index);
                    if (function.Length > 0 && !AllowedFunctions.Contains(function))
                    {
                        return $"it calls {function}(, which isn't an allowed function";
                    }
                    open.Push(')');
                    break;
                case '[':
                    open.Push(']');
                    break;
                case ')':
                case ']':
                    if (open.Count == 0 || open.Pop() != character)
                    {
                        return "its brackets are unbalanced";
                    }
                    break;
            }
        }
        if (quote != '\0')
        {
            return "its quotes are unbalanced";
        }
        if (open.Count != 0)
        {
            return "its brackets are unbalanced";
        }
        return null;
    }

    /// <summary>
    /// The name directly before the <c>(</c> at <paramref name="openIndex"/>: the run of name characters (letters,
    /// digits, <c>-</c>, <c>_</c> and anything outside ASCII) that ends there.  Empty for a plain bracket, such as
    /// the inner one in <c>calc(100% - (2 * 1rem))</c>.  CSS reads a function only when its name touches the bracket,
    /// and escapes and comments are refused before this runs, so nothing can sit between them.
    /// </summary>
    private static string FunctionNameBefore(string value, int openIndex)
    {
        int start = openIndex;
        while (start > 0 && IsNameCharacter(value[start - 1]))
        {
            start--;
        }
        return value.Substring(start, openIndex - start);
    }

    private static bool IsNameCharacter(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || character == '-' || character == '_' || character > '\u007f';
    }
}
