using Windows.System;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using UnoQuickstart.ViewModels;

namespace UnoQuickstart.Views;

public partial class AddNameView : ContentDialog
{
    public AddNameView() => InitializeComponent();

    // Submit through the same validation as the Add button.
    private void OnNameKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key != VirtualKey.Enter || DataContext is not AddNameViewModel model)
        {
            return;
        }

        args.Handled = true;
        if (model.AcceptCommand.CanExecute(null))
        {
            model.AcceptCommand.Execute(null);
        }
    }
}
