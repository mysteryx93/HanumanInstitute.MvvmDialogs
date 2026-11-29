using System.Windows.Input;

namespace MauiGallery.Views;

/// <summary>
/// Pairs a native checkbox with a caption that also toggles the setting.
/// </summary>
public partial class LabeledCheckBox : ContentView
{
    /// <summary>
    /// Stores the caption displayed alongside the checkbox.
    /// </summary>
    public static readonly BindableProperty TextProperty =
        BindableProperty.Create(nameof(Text), typeof(string), typeof(LabeledCheckBox), string.Empty);

    /// <summary>
    /// Stores the selection shared by the checkbox and its caption.
    /// </summary>
    public static readonly BindableProperty IsCheckedProperty =
        BindableProperty.Create(nameof(IsChecked), typeof(bool), typeof(LabeledCheckBox), false, BindingMode.TwoWay);

    /// <summary>
    /// Creates the labeled checkbox and binds its caption and selection.
    /// </summary>
    public LabeledCheckBox()
    {
        ToggleCommand = new Command(() => IsChecked = !IsChecked);
        InitializeComponent();
    }

    /// <summary>
    /// Toggles the selection when the caption is tapped.
    /// </summary>
    public ICommand ToggleCommand { get; }

    /// <summary>
    /// Gets or sets the visible caption and accessible checkbox name.
    /// </summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// Gets or sets the current selection.
    /// </summary>
    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }
}
