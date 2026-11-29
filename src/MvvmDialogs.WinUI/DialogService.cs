using HanumanInstitute.MvvmDialogs.WinUI.Navigation;

#if MVVMDIALOGS_UNO
namespace HanumanInstitute.MvvmDialogs.Uno;
#else
namespace HanumanInstitute.MvvmDialogs.WinUI;
#endif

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

        protected override Type? GetViewType(IView? view) =>
        view is ViewWrapper page ? page.ViewType : base.GetViewType(view);
}
