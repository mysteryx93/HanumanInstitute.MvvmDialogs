namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public abstract class NavigationTestBase
{
    protected IDialogService DialogService => field ??= new DialogService(DialogManager);
    protected DialogManager DialogManager => field ??= CreateManager();
    protected NavigationManager NavigationManager => DialogManager.Navigations[0];

    protected static DialogManager CreateManager(FakeLogger<DialogManager> logger = null) =>
        new(new ViewLocatorBase { ForceSinglePageNavigation = true }, logger: logger, dispatcher: new FakeImmediateDispatcher());
}
