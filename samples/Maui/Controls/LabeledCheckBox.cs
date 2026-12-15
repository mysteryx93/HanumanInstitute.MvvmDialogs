namespace MvvmDialogs.Samples.Maui;

/// <summary>
/// A checkbox with a caption that toggles it, since MAUI's CheckBox has no caption.
/// </summary>
public partial class LabeledCheckBox : ContentView
{
    /// <summary>
    /// Identifies the caption.
    /// </summary>
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text), typeof(string), typeof(LabeledCheckBox), string.Empty,
        propertyChanged: (b, _, n) => ((LabeledCheckBox)b).ShowText((string)n));

    /// <summary>
    /// Identifies whether the box is checked.
    /// </summary>
    public static readonly BindableProperty IsCheckedProperty = BindableProperty.Create(
        nameof(IsChecked), typeof(bool), typeof(LabeledCheckBox), false, BindingMode.TwoWay,
        propertyChanged: (b, _, n) => ((LabeledCheckBox)b)._checkBox.IsChecked = (bool)n);

    private readonly CheckBox _checkBox = new() { VerticalOptions = LayoutOptions.Center };
    private readonly Label _caption = new() { VerticalTextAlignment = TextAlignment.Center };

    /// <summary>
    /// Builds the checkbox and its caption.
    /// </summary>
    public LabeledCheckBox()
    {
        _checkBox.CheckedChanged += (_, e) => IsChecked = e.Value;
        // The checkbox carries the caption for screen readers.
        AutomationProperties.SetIsInAccessibleTree(_caption, false);
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => IsChecked = !IsChecked;
        _caption.GestureRecognizers.Add(tap);
        Content = new HorizontalStackLayout
        {
            Spacing = 4,
            Children = { _checkBox, _caption }
        };
    }

    /// <summary>
    /// Gets or sets the caption.
    /// </summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the box is checked.
    /// </summary>
    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    private void ShowText(string text)
    {
        _caption.Text = text;
        SemanticProperties.SetDescription(_checkBox, text);
    }
}
