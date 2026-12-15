namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

public class FakeForwardingFactory(IDialogFactory chain) : DialogFactoryBaseSync(chain);
