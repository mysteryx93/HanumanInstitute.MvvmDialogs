using Avalonia.Data;
using HanumanInstitute.MvvmDialogs.Collections;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

[Trait("Category", "Integration")]
public class CollectionViewBindingTests
{
    [Theory(Explicit = true)]
    [InlineData("B", "C", 1)]
    [InlineData("C", "D", 2)]
    [InlineData(null, "C", 1)]
    public async Task ProjectionChange_BoundSelector_KeepsSelectionConsistent(string excluded, string expected, int index)
    {
        await using var ui = new HeadlessSession();
        await ui.Run(() =>
        {
            using var view = new SortedCollectionView<string>(["A", "B", "C", "D"])
            {
                CurrentItem = "C"
            };
            var control = new ComboBox
            {
                ItemsSource = view
            };
            using var binding = control.Bind(
                ComboBox.SelectedItemProperty,
                new Binding(nameof(view.CurrentItem))
                {
                    Source = view,
                    Mode = BindingMode.TwoWay
                });
            var selections = new List<string>();
            view.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(view.CurrentItem))
                {
                    selections.Add(view.CurrentItem);
                }
            };

            if (excluded is null)
            {
                view.Comparer = Comparer<string>.Create((x, y) => string.CompareOrdinal(y, x));
            }
            else
            {
                view.Filter = x => x != excluded;
            }
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(expected, view.CurrentItem);
            Assert.Equal(index, view.CurrentPosition);
            Assert.Equal(expected, control.SelectedItem);
            Assert.Equal(index, control.SelectedIndex);
            if (excluded == "C")
            {
                Assert.NotEmpty(selections);
            }
            Assert.All(selections, x => Assert.Equal(expected, x));
        });
    }
}
