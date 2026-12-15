using System.Collections;

namespace Searchus.Avalonia;

/// <summary>
/// Read-only <see cref="IList"/> over search results, so that the list box reads only the rows it shows
/// instead of copying every result (Avalonia copies sources that are not <see cref="IList"/>).
/// </summary>
internal sealed class ResultsView(IReadOnlyList<FuzzyResult<object>> results) : IList
{
    public IReadOnlyList<FuzzyResult<object>> Results { get; } = results;

    public int Count => Results.Count;

    public bool IsReadOnly => true;

    public bool IsFixedSize => true;

    public bool IsSynchronized => false;

    public object SyncRoot => this;

    public object? this[int index]
    {
        get => Results[index];
        set => throw new NotSupportedException();
    }

    public int IndexOf(object? value)
    {
        for (var i = 0; i < Results.Count; i++)
        {
            if (ReferenceEquals(Results[i], value))
            {
                return i;
            }
        }

        return -1;
    }

    public bool Contains(object? value) => IndexOf(value) >= 0;

    public IEnumerator GetEnumerator() => Results.GetEnumerator();

    public void CopyTo(Array array, int index)
    {
        for (var i = 0; i < Results.Count; i++)
        {
            array.SetValue(Results[i], index + i);
        }
    }

    public int Add(object? value) => throw new NotSupportedException();

    public void Clear() => throw new NotSupportedException();

    public void Insert(int index, object? value) => throw new NotSupportedException();

    public void Remove(object? value) => throw new NotSupportedException();

    public void RemoveAt(int index) => throw new NotSupportedException();
}
