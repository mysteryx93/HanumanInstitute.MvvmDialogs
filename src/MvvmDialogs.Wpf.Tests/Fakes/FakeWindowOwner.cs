namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

public class FakeWindowOwner : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged { add { } remove { } }
}
