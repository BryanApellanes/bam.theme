using System.Text;

namespace Bam.Theme;

/// <summary>
/// A brand's look for a site's own pages and its phone app: logo, colours, font and corner radius, with a light and a
/// dark set of colours.  A site serves <see cref="ToCss"/> as <c>/theme.css</c> after its own stylesheet, so a brand
/// changes the CSS custom properties the stylesheet already reads and never supplies script, HTML or CSS of its own.
/// The phone app reads the same values from its settings.  Every value goes through <see cref="ThemeValue"/>.
/// </summary>
/// <remarks>
/// Every colour set, alone or beside the other, gives all of <see cref="ThemeColors.Background"/>,
/// <see cref="ThemeColors.Foreground"/>, <see cref="ThemeColors.Muted"/> and <see cref="ThemeColors.Card"/> (the text
/// and the surfaces it sits on) or none of them, and <see cref="Validate"/> refuses one that gives only some: the
/// colours it left out would come from the stylesheet's own defaults, which were chosen for the stylesheet's
/// colours, not the brand's, and the text could be unreadable.  A set giving only an accent, say, still passes.
/// With only one colour set (the other null or empty), that set is used in both modes.  With both,
/// <see cref="Light"/> applies by default and <see cref="Dark"/> when the reader asks for a dark scheme, and the dark
/// set must give every colour the light set gives: <see cref="Validate"/> refuses a partial dark set, so no dark page
/// silently keeps a light colour.  A colour neither set gives keeps the stylesheet's own value.
/// </remarks>
public sealed record SiteTheme
{
    /// <summary>
    /// The logo's address: a root-relative path such as <c>/logo.svg</c> or an absolute http(s) URL, with no white
    /// space, quotes or angle brackets.  Null means no logo.  It isn't written into the CSS.  Under bam.sites' content
    /// policy (<c>img-src 'self' data:</c>) a host serves its logo from the site itself, so use a root-relative path.
    /// </summary>
    public string? Logo { get; init; }

    /// <summary>Font family for the pages, <c>--font</c> (for example <c>Inter, sans-serif</c>).</summary>
    public string? Font { get; init; }

    /// <summary>Corner radius, <c>--radius</c> (for example <c>0.5rem</c>).</summary>
    public string? Radius { get; init; }

    /// <summary>Colours for the light scheme, or for both when <see cref="Dark"/> is null or empty.</summary>
    public ThemeColors? Light { get; init; }

    /// <summary>
    /// Colours for the dark scheme, or for both when <see cref="Light"/> is null or empty.  With both sets given, it
    /// must give every colour <see cref="Light"/> gives.
    /// </summary>
    public ThemeColors? Dark { get; init; }

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> naming the first value that isn't usable: a logo that isn't a
    /// root-relative path or an http(s) URL, a font, radius or colour that isn't a single CSS value, or a dark set that
    /// leaves out a colour the light set gives, or a set that gives some but not all of the text and surface colours.
    /// </summary>
    /// <exception cref="InvalidOperationException">A value isn't usable.</exception>
    public void Validate()
    {
        if (Logo is not null && !IsLogoAddress(Logo))
        {
            throw new InvalidOperationException($"{nameof(SiteTheme)}.{nameof(Logo)} must be a root-relative path or an absolute http(s) URL, with no white space, quotes or angle brackets.");
        }
        foreach (ThemeDeclaration declaration in Shared())
        {
            ThemeValue.Check(nameof(SiteTheme), declaration.Name, declaration.Value);
        }
        Light?.Validate($"{nameof(SiteTheme)}.{nameof(Light)}");
        Dark?.Validate($"{nameof(SiteTheme)}.{nameof(Dark)}");
        ThemeColors? light = Usable(Light);
        ThemeColors? dark = Usable(Dark);
        if (light is not null && dark is not null)
        {
            IReadOnlyList<ThemeDeclaration> darkDeclarations = dark.Declarations();
            foreach (ThemeDeclaration lightDeclaration in light.Declarations())
            {
                if (lightDeclaration.IsSet && !darkDeclarations.Single(declaration => declaration.Name == lightDeclaration.Name).IsSet)
                {
                    throw new InvalidOperationException($"{nameof(SiteTheme)}.{nameof(Dark)}.{lightDeclaration.Name} is required because {nameof(SiteTheme)}.{nameof(Light)}.{lightDeclaration.Name} is set: a dark set gives every colour the light set gives.");
                }
            }
        }
        if (light is not null)
        {
            RequireTextAndSurfaces(nameof(Light), light);
        }
        if (dark is not null)
        {
            RequireTextAndSurfaces(nameof(Dark), dark);
        }
    }

    /// <summary>
    /// The colours a set must give together: the text and the surfaces it sits on.
    /// </summary>
    private static readonly IReadOnlyList<string> TextAndSurfaces = new List<string>
    {
        nameof(ThemeColors.Background), nameof(ThemeColors.Foreground), nameof(ThemeColors.Muted), nameof(ThemeColors.Card),
    };

    private static void RequireTextAndSurfaces(string setName, ThemeColors colors)
    {
        List<ThemeDeclaration> group = colors.Declarations().Where(declaration => TextAndSurfaces.Contains(declaration.Name)).ToList();
        ThemeDeclaration? given = group.FirstOrDefault(declaration => declaration.IsSet);
        ThemeDeclaration? missing = group.FirstOrDefault(declaration => !declaration.IsSet);
        if (given is not null && missing is not null)
        {
            throw new InvalidOperationException($"{nameof(SiteTheme)}.{setName}.{missing.Name} is required because {nameof(SiteTheme)}.{setName}.{given.Name} is set: a colour set gives all of Background, Foreground, Muted and Card, or none of them.");
        }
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
        if (value.Length == 0 || value.Any(character => char.IsControl(character) || char.IsWhiteSpace(character) || character == '"' || character == '\'' || character == '<' || character == '>'))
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
