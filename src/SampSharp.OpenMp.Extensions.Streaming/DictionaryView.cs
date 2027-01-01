using System.Collections;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// The entries of a dictionary of a layer. Unlike <see cref="IReadOnlyDictionary{TKey,TValue}" />, going through them
/// with foreach allocates nothing.
/// </summary>
/// <typeparam name="TKey">The type of the keys.</typeparam>
/// <typeparam name="TValue">The type of the values.</typeparam>
public readonly struct DictionaryView<TKey, TValue> : IReadOnlyCollection<KeyValuePair<TKey, TValue>>
    where TKey : notnull
{
    private readonly Dictionary<TKey, TValue> _dictionary;

    internal DictionaryView(Dictionary<TKey, TValue> dictionary)
    {
        _dictionary = dictionary;
    }

    /// <inheritdoc />
    public int Count => _dictionary.Count;

    /// <summary>Gets the enumerator of the entries.</summary>
    public Dictionary<TKey, TValue>.Enumerator GetEnumerator() => _dictionary.GetEnumerator();

    IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
