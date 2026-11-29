using System.Globalization;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace MauiWorkspace.Views;

/// <summary>
/// Compares a document header with the workspace's selected document.
/// </summary>
public class SelectedDocumentConverter : IMultiValueConverter
{
    /// <inheritdoc />
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values is [DocumentViewModel document, var selected] && ReferenceEquals(document, selected);

    /// <inheritdoc />
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
