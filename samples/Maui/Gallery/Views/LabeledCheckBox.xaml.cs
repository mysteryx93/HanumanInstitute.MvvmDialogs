using System.Windows.Input;

namespace MauiGallery.Views;

public partial class LabeledCheckBox : ContentView
{
    public static readonly BindableProperty TextProperty =
        BindableProperty.Create(nameof(Text), typeof(string), typeof(LabeledCheckBox), string.Empty);

    public static readonly BindableProperty IsCheckedProperty =
        BindableProperty.Create(nameof(IsChecked), typeof(bool), typeof(LabeledCheckBox), false, BindingMode.TwoWay);

    public LabeledCheckBox()
    {
        ToggleCommand = new Command(() => IsChecked = !IsChecked);
        InitializeComponent();
    }

    /// <summary>
    /// Toggles the selection when the caption is tapped.
    /// </summary>
    public ICommand ToggleCommand { get; }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }
}
