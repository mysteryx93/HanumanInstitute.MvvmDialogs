using System.Linq;
using System.Windows.Controls;
using System.Windows.Data;
using HanumanInstitute.MvvmDialogs.Collections;

namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

[Collection(nameof(WpfCollection))]
[Trait("Category", "Integration")]
public class CollectionViewBindingTests(WpfSession session)
{
    [Theory(Explicit = true)]
    [InlineData(1, "C", 1)]
    [InlineData(2, "B", 1)]
    public Task RemoveAt_SelectedRow_ReconcilesTwoWayIndexAndAcceptsNextSelection(int removed, string item, int index) =>
        session.RunAsync(async () =>
        {
            using var view = new CollectionView<string>(["A", "B", "C"]);
            var selector = new ComboBox { ItemsSource = view };
            selector.SetBinding(ComboBox.SelectedIndexProperty, new Binding(nameof(view.CurrentPosition))
            {
                Source = view,
                Mode = BindingMode.TwoWay
            });
            selector.SetCurrentValue(ComboBox.SelectedIndexProperty, removed);
            Assert.Equal(removed, view.CurrentPosition);

            view.RemoveAt(removed);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            Assert.Equal(item, selector.SelectedItem);
            Assert.Equal(index, selector.SelectedIndex);
            Assert.Equal(item, view.CurrentItem);
            Assert.Equal(index, view.CurrentPosition);
            selector.SetCurrentValue(ComboBox.SelectedIndexProperty, 0);
            Assert.Equal("A", view.CurrentItem);
            view.Clear();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal(-1, selector.SelectedIndex);
            Assert.Null(view.CurrentItem);
        });

    [Theory(Explicit = true)]
    [InlineData("B", "C", 1)]
    [InlineData("C", "D", 2)]
    [InlineData(null, "C", 1)]
    public Task ProjectionChange_BoundSelector_KeepsSelectionConsistent(string? excluded, string expected, int index) =>
        session.RunAsync(async () =>
        {
            using var view = new SortedCollectionView<string>(["A", "B", "C", "D"]) { CurrentItem = "C" };
            var selector = new ListBox { ItemsSource = view };
            selector.SetBinding(ListBox.SelectedItemProperty, new Binding(nameof(view.CurrentItem))
            {
                Source = view,
                Mode = BindingMode.TwoWay
            });
            Assert.Equal(2, selector.SelectedIndex);
            Assert.Equal("C", selector.SelectedItem);

            if (excluded == null)
            {
                view.Comparer = Comparer<string>.Create((x, y) => string.CompareOrdinal(y, x));
            }
            else
            {
                view.Filter = x => x != excluded;
            }
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            Assert.Equal(expected, view.CurrentItem);
            Assert.Equal(index, view.CurrentPosition);
            Assert.Equal(expected, selector.SelectedItem);
            Assert.Equal(index, selector.SelectedIndex);
            Assert.Equal(expected, Assert.Single(selector.SelectedItems.Cast<string>()));
        });
}
