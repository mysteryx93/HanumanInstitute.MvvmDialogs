namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// Pairs a typed value with its display text.
/// </summary>
/// <typeparam name="T">The value type.</typeparam>
/// <param name="value">The value represented by the item.</param>
/// <param name="text">The text displayed in a control.</param>
public class ListItem<T>(T value, string text)
{
    /// <summary>
    /// Gets or sets the value represented by the item.
    /// </summary>
    public T Value { get; set; } = value;

    /// <summary>
    /// Gets or sets the display text.
    /// </summary>
    public string Text { get; set; } = text;

    /// <inheritdoc />
    public override string ToString() => Text;
}
