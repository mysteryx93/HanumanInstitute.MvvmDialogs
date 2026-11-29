using System.Windows.Threading;

namespace WpfGallery.Views;

/// <summary>
/// Hosts the country list and its selection controls.
/// </summary>
public partial class SelectionTabView : UserControl
{
    /// <summary>
    /// Creates the selection example.
    /// </summary>
    public SelectionTabView() => InitializeComponent();

    // WPF can clear selection while it processes a collection reset. Commit after it settles.
    private void OnCountrySelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var list = (ListBox)sender;
        Dispatcher.InvokeAsync(
            () => list.GetBindingExpression(ListBox.SelectedItemProperty)?.UpdateSource(),
            DispatcherPriority.DataBind);
    }
}
