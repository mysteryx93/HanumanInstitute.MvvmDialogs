using System.Collections.ObjectModel;
using HanumanInstitute.MvvmDialogs.Collections;

namespace HanumanInstitute.MvvmDialogs.Tests.Collections;

public class ListItemCollectionViewTests
{
    [Fact]
    public void SelectedValue_NullChoice_SelectsItemAndNotifiesBinding()
    {
        using var choices = new ListItemCollectionView<string?>();
        choices.Add("custom", "Custom");
        var automatic = choices.Add(null, "Automatic");
        var notifications = new List<string?>();
        choices.PropertyChanged += (_, e) => notifications.Add(e.PropertyName);

        choices.SelectedValue = null;

        Assert.Same(automatic, choices.CurrentItem);
        Assert.Contains(nameof(choices.SelectedValue), notifications);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void From_ListItemSource_NotifiesSelectedValue(bool readOnly)
    {
        var item = new ListItem<string>("old", "Old");
        var source = new ObservableCollection<ListItem<string>>([item]);
        var readOnlySource = new ReadOnlyObservableCollection<ListItem<string>>(source);
        using var view = readOnly ? ListItemCollectionView<string>.From(readOnlySource) : ListItemCollectionView<string>.From(source);
        var changes = new List<string?>();
        view.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        item.Value = "new";

        Assert.Same(readOnly ? (IReadOnlyList<ListItem<string>>)readOnlySource : source, view.Source);
        Assert.Equal("new", view.SelectedValue);
        Assert.Equal([nameof(view.SelectedValue)], changes);
    }

    [Fact]
    public void SelectedValue_ReadOnlyListItemSource_SelectsMatchingChoice()
    {
        var first = new ListItem<string>("first", "First");
        var second = new ListItem<string>("second", "Second");
        var owner = new ObservableCollection<ListItem<string>>([first, second]);
        using var view = ListItemCollectionView<string>.From(new ReadOnlyObservableCollection<ListItem<string>>(owner));

        view.SelectedValue = "second";

        Assert.Same(second, view.CurrentItem);
        Assert.Equal(1, view.CurrentPosition);
        Assert.Throws<NotSupportedException>(() => view.Add("third", "Third"));
    }

    [Fact]
    public void SelectedItem_ValueChanges_NotifiesSelectedValue()
    {
        var item = new ListItem<string>("old", "Old");
        using var view = new ListItemCollectionView<string>([item]);
        var changes = new List<string?>();
        view.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        item.Value = "new";

        Assert.Equal("new", view.SelectedValue);
        Assert.Contains(nameof(view.SelectedValue), changes);
    }

    [Fact]
    public void SelectedItem_Changes_OldItemNoLongerNotifies()
    {
        var first = new ListItem<string>("a", "A");
        var second = new ListItem<string>("b", "B");
        using var view = new ListItemCollectionView<string>([first, second]) { CurrentItem = second };
        var changes = new List<string?>();
        view.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        first.Value = "changed";

        Assert.Empty(changes);
        Assert.Equal("b", view.SelectedValue);
    }

    [Fact]
    public void Dispose_ListItemView_DetachesFromSelectedItem()
    {
        var item = new ListItem<string>("old", "Old");
        using var view = new ListItemCollectionView<string>([item]);
        var changes = new List<string?>();
        view.PropertyChanged += (_, args) => changes.Add(args.PropertyName);
        view.Dispose();

        item.Value = "new";

        Assert.Empty(changes);
    }

    [Fact]
    public void Text_Changes_NotifiesItemBindings()
    {
        var item = new ListItem<string>("a", "A");
        var changes = new List<string?>();
        item.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        item.Text = "New";

        Assert.Equal([nameof(item.Text)], changes);
    }
}
