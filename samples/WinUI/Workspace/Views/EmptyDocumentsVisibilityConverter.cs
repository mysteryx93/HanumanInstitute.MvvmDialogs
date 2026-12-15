using Microsoft.UI.Xaml.Data;

namespace MvvmDialogs.Samples.Workspace.Views;

/// <summary>
/// Shows the workspace placeholder when there are no open documents.
/// </summary>
public partial class EmptyDocumentsVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        value is 0 ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
