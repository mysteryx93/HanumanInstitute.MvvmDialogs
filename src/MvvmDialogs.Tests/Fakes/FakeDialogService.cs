namespace HanumanInstitute.MvvmDialogs.Tests;

public class FakeDialogService(IDialogManager manager, Func<Type, object?>? factory = null)
    : DialogServiceBase(manager, factory);
