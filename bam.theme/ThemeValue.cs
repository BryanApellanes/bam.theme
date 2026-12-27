namespace Bam.Theme;

/// <summary>
/// The checks every theme value passes before it is written into a stylesheet or a <c>style</c> attribute.  A value
/// must stay one CSS value: it can't end its declaration and start another, open a comment, load a resource or leave
/// a quote or bracket open for the next declaration to fall into.  <c>SiteTheme</c> and the account pages'
/// <c>AccountTheme</c> both use these checks, so there is one copy (bamtk#549).
/// </summary>
public static class ThemeValue
{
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
        return FindUnbalanced(value);
    }

    /// <summary>
    /// Walks the value once: quotes must close, and round and square brackets outside quotes must close in order.
    /// Brackets inside a quoted string are text, as CSS reads them.
    /// </summary>
    private static string? FindUnbalanced(string value)
    {
        Stack<char> open = new Stack<char>();
        char quote = '\0';
        foreach (char character in value)
        {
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
                case '(':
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
}
