using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using LiveChartsCore.Kernel.Observers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreTests.CoreObjectsTests;

// The observer walks the items of the collections a chart gives it: lists by index, other
// collections of class items through IEnumerable<object>. Every item is reported to the per-item
// callbacks and its PropertyChanged is followed until the collection is let go.
[TestClass]
public class CollectionDeepObserverWalkTests
{
    public class Item : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public void Change() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Value"));
    }

    private static Item[] Items(int count) => [.. Enumerable.Range(0, count).Select(_ => new Item())];

    public static IEnumerable<object[]> Collections =>
    [
        ["ObservableCollection", (Item[] items) => (IEnumerable<Item>)new ObservableCollection<Item>(items)],
        ["List", (Item[] items) => (IEnumerable<Item>)new List<Item>(items)],
        ["array", (Item[] items) => (IEnumerable<Item>)items],
        ["HashSet", (Item[] items) => (IEnumerable<Item>)new HashSet<Item>(items)],
        ["Queue", (Item[] items) => (IEnumerable<Item>)new Queue<Item>(items)],
        ["LINQ query", (Item[] items) => items.Where(_ => true)],
    ];

    [TestMethod]
    [DynamicData(nameof(Collections))]
    public void EveryItemIsWalked_UntilTheCollectionIsLetGo(string kind, System.Func<Item[], IEnumerable<Item>> create)
    {
        var items = Items(3);
        var changes = 0;
        var added = new List<object>();
        var removed = new List<object>();
        var observer = new CollectionDeepObserver(() => changes++, added.Add, removed.Add);

        observer.Initialize(create(items));

        CollectionAssert.AreEquivalent(items, added, $"{kind}: every item is reported when the collection is set");

        items[1].Change();
        Assert.AreEqual(1, changes, $"{kind}: an item's property change updates the chart");

        observer.Dispose();

        CollectionAssert.AreEquivalent(items, removed, $"{kind}: every item is reported when the collection is let go");

        items[1].Change();
        Assert.AreEqual(1, changes, $"{kind}: a let-go item no longer updates the chart");
    }

    [TestMethod]
    public void AddedRemovedAndReplacedItems_AreWalked()
    {
        var items = Items(2);
        var collection = new ObservableCollection<Item>(items);
        var changes = 0;
        var added = new List<object>();
        var removed = new List<object>();
        var observer = new CollectionDeepObserver(() => changes++, added.Add, removed.Add);
        observer.Initialize(collection);
        added.Clear();
        changes = 0;

        var newItem = new Item();
        collection.Add(newItem);
        CollectionAssert.AreEqual(new object[] { newItem }, added);

        var replacement = new Item();
        collection[0] = replacement;
        CollectionAssert.AreEqual(new object[] { items[0] }, removed);
        CollectionAssert.AreEqual(new object[] { newItem, replacement }, added);

        _ = collection.Remove(items[1]);
        CollectionAssert.AreEqual(new object[] { items[0], items[1] }, removed);

        changes = 0;
        items[0].Change();
        items[1].Change();
        Assert.AreEqual(0, changes, "removed and replaced items no longer update the chart");

        newItem.Change();
        replacement.Change();
        Assert.AreEqual(2, changes, "added items update the chart");
    }

    [TestMethod]
    public void NullItems_AreReportedLikeAnyOther()
    {
        var added = new List<object?>();
        var observer = new CollectionDeepObserver(() => { }, x => added.Add(x));

        observer.Initialize(new List<Item?> { null, new() });

        Assert.AreEqual(2, added.Count);
        Assert.IsNull(added[0]);
    }
}
