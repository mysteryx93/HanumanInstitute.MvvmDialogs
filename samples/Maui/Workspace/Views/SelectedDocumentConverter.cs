using System.Globalization;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace MauiWorkspace.Views;

public class SelectedDocumentConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values is [DocumentViewModel document, var selected] && ReferenceEquals(document, selected);
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
