namespace HanumanInstitute.MvvmDialogs.Tests.Navigation;

public class FakeSlots() : NavigationSlots<FakeSlot, string>(new FakeSlot(), new FakeSlot())
{
    public const string Immediate = "none";

    public bool Ready { get; set; } = true;

    public Task Animation { get; set; } = Task.CompletedTask;

    public List<(string Transition, FakeSlot Outgoing, FakeSlot Incoming, bool Forward)> Animations { get; } = [];

    protected override object? GetContent(FakeSlot slot) => slot.Content;

    protected override void SetContent(FakeSlot slot, object? view) => slot.Content = view;

    protected override bool CanAnimate => Ready;

    protected override bool PresentsImmediately(string transition) => transition == Immediate;

    protected override Task AnimateAsync(string transition, FakeSlot outgoing, FakeSlot incoming, bool forward, CancellationToken cancellationToken)
    {
        Animations.Add((transition, outgoing, incoming, forward));
        return Animation;
    }
}
