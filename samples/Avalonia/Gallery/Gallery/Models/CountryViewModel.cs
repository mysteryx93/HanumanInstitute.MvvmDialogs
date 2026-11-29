namespace MvvmDialogs.Samples;

/// <summary>
/// Identifies a country or territory in the gallery.
/// </summary>
/// <param name="Name">The common name displayed in the list.</param>
/// <param name="Code">The two-letter country code.</param>
public record CountryViewModel(string Name, string Code)
{
    /// <summary>
    /// Gets the name and alpha-2 code displayed in the list.
    /// </summary>
    public string Label => $"{Name} · {Code}";
}
