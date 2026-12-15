using HanumanInstitute.MvvmDialogs.WinUI.Navigation;

namespace HanumanInstitute.MvvmDialogs.WinUI;

/// <summary>
/// Opens WinUI dialogs from view models through the shared dialog service.
/// </summary>
public class DialogService : DialogServiceBase
{
    /// <summary>
    /// Creates a service on the WinUI thread with the default dialog manager.
    /// </summary>
    public DialogService()
        : this(null)
    {
    }

    /// <summary>
    /// Creates a service with the supplied dialog manager and view-model factory.
    /// </summary>
    /// <param name="dialogManager">The manager that controls dialogs.</param>
    /// <param name="viewModelFactory">The factory used to create view models.</param>
    public DialogService(IDialogManager? dialogManager = null, Func<Type, object?>? viewModelFactory = null)
        : base(dialogManager ?? new DialogManager(), viewModelFactory)
    {
    }

    /// <inheritdoc />
    protected override Type? GetViewType(IView? view) =>
        view is ViewNavigationWrapper page ? page.ViewType : base.GetViewType(view);
}
