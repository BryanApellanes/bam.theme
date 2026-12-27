using System.Text;

namespace Bam.Theme;

/// <summary>
/// A brand's look for a site's own pages and its phone app: logo, colours, font and corner radius, with a light and a
/// dark set of colours.  A site serves <see cref="ToCss"/> as <c>/theme.css</c> after its own stylesheet, so a brand
/// changes the CSS custom properties the stylesheet already reads and never supplies script, HTML or CSS of its own.
/// The phone app reads the same values from its settings.  Every value goes through <see cref="ThemeValue"/>.
/// </summary>
/// <remarks>
/// With only one colour set, that set is used in both modes.  With both, <see cref="Light"/> applies by default and
/// <see cref="Dark"/> when the reader asks for a dark scheme; a colour the dark set leaves out then keeps the light
/// set's value, or the stylesheet's own when neither set gives one.
/// </remarks>
public sealed record SiteTheme
{
    /// <summary>
    /// The logo's address: a root-relative path such as <c>/logo.svg</c> or an absolute http(s) URL.  Null means no
    /// logo.  It isn't written into the CSS.
    /// </summary>
    public string? Logo { get; init; }

    /// <summary>Font family for the pages, <c>--font</c> (for example <c>Inter, sans-serif</c>).</summary>
    public string? Font { get; init; }

    /// <summary>Corner radius, <c>--radius</c> (for example <c>0.5rem</c>).</summary>
    public string? Radius { get; init; }

    /// <summary>Colours for the light scheme, or for both when <see cref="Dark"/> is null.</summary>
    public ThemeColors? Light { get; init; }

    /// <summary>Colours for the dark scheme, or for both when <see cref="Light"/> is null.</summary>
    public ThemeColors? Dark { get; init; }

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> naming the first value that isn't usable: a logo that isn't a
    /// root-relative path or an http(s) URL, or a font, radius or colour that isn't a single CSS value.
    /// </summary>
    /// <exception cref="InvalidOperationException">A value isn't usable.</exception>
    public void Validate()
    {
        if (Logo is not null && !IsLogoAddress(Logo))
        {
            throw new InvalidOperationException($"{nameof(SiteTheme)}.{nameof(Logo)} must be a root-relative path or an absolute http(s) URL.");
        }
        foreach (ThemeDeclaration declaration in Shared())
        {
            ThemeValue.Check(nameof(SiteTheme), declaration.Name, declaration.Value);
        }
        Light?.Validate($"{nameof(SiteTheme)}.{nameof(Light)}");
        Dark?.Validate($"{nameof(SiteTheme)}.{nameof(Dark)}");
    }

    /// <summary>
    /// The theme as a stylesheet: a <c>:root</c> rule with the font, radius and default colours, and a
    /// <c>prefers-color-scheme: dark</c> rule with the dark colours.  Values are trimmed and unset values are left
    /// out; a theme with nothing set gives an empty string.  Validates first.
    /// </summary>
    /// <returns>CSS to serve after the site's own stylesheet.</returns>
    /// <exception cref="InvalidOperationException">A value isn't usable (see <see cref="Validate"/>).</exception>
    public string ToCss()
    {
        Validate();
        ThemeColors? light = Usable(Light) ?? Usable(Dark);
        ThemeColors? dark = Usable(Dark) ?? Usable(Light);

        StringBuilder root = new StringBuilder();
        AppendAll(root, Shared());
        if (light is not null)
        {
            AppendAll(root, light.Declarations());
        }
        StringBuilder darkRoot = new StringBuilder();
        if (dark is not null)
        {
            AppendAll(darkRoot, dark.Declarations());
        }

        StringBuilder css = new StringBuilder();
        if (root.Length > 0)
        {
            css.Append(":root{").Append(root).Append("}\n");
        }
        if (darkRoot.Length > 0)
        {
            css.Append("@media (prefers-color-scheme: dark){:root{").Append(darkRoot).Append("}}\n");
        }
        return css.ToString();
    }

    private IReadOnlyList<ThemeDeclaration> Shared()
    {
        return new List<ThemeDeclaration>
        {
            new ThemeDeclaration(nameof(Font), "--font", Font),
            new ThemeDeclaration(nameof(Radius), "--radius", Radius),
        };
    }

    private static ThemeColors? Usable(ThemeColors? colors)
    {
        return colors is null || colors.IsEmpty ? null : colors;
    }

    private static void AppendAll(StringBuilder css, IEnumerable<ThemeDeclaration> declarations)
    {
        foreach (ThemeDeclaration declaration in declarations)
        {
            if (declaration.IsSet)
            {
                css.Append(declaration.Property).Append(':').Append(declaration.Value!.Trim()).Append(';');
            }
        }
    }

    private static bool IsLogoAddress(string value)
    {
        if (value.Length == 0 || value.Any(character => char.IsControl(character) || char.IsWhiteSpace(character)))
        {
            return false;
        }
        if (value[0] == '/')
        {
            return value.Length == 1 || (value[1] != '/' && value[1] != '\\');
        }
        return Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
    }
}
