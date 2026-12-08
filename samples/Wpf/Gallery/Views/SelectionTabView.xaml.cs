using System.Windows.Threading;

namespace WpfGallery.Views;

public partial class SelectionTabView : UserControl
{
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
