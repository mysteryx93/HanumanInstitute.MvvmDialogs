using System.Collections.Generic;
using System.Threading;

namespace HanumanInstitute.MvvmDialogs.WinUI.Tests;

public class FakePageTransition : INavigationPageTransition<FrameworkElement>
{
    public Exception? Failure { get; set; }

    public List<bool> Directions { get; } = [];

    public Task AnimateAsync(FrameworkElement? from, FrameworkElement? to, bool forward, CancellationToken cancellationToken)
    {
        Directions.Add(forward);
        return Failure == null ? Task.CompletedTask : Task.FromException(Failure);
    }
}
