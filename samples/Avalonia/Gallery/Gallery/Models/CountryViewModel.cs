namespace MvvmDialogs.Samples;

/// <summary>
/// Identifies a country or territory in the gallery.
/// </summary>
/// <param name="Name">The common name displayed in the list.</param>
/// <param name="Code">The two-letter country code.</param>
/// <summary>
/// A country or territory listed in the Selection tab.
/// </summary>
public record CountryViewModel(string Name, string Code)
{
    public string Label => $"{Name} · {Code}";
}
