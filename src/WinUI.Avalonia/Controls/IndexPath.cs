using System.Globalization;

namespace WinUI.Avalonia.Controls;

/// <summary>Immutable, zero-based coordinates of an element in a hierarchical collection.</summary>
public sealed class IndexPath : IComparable<IndexPath>, IEquatable<IndexPath>
{
    private readonly int[] _indices;

    private IndexPath(int[] indices) => _indices = indices;

    internal static IndexPath Root { get; } = new([]);

    public static IndexPath CreateFrom(int index) => new([index]);

    public static IndexPath CreateFrom(int groupIndex, int itemIndex) => new([groupIndex, itemIndex]);

    public static IndexPath CreateFromIndices(IList<int>? indices) =>
        indices is { Count: > 0 } ? new(indices.ToArray()) : Root;

    public int GetSize() => _indices.Length;

    public int GetAt(int index) => (uint)index < (uint)_indices.Length
        ? _indices[index] : throw new ArgumentOutOfRangeException(nameof(index));

    public int CompareTo(IndexPath? other) =>
        other is null ? 1 : Math.Sign(_indices.AsSpan().SequenceCompareTo(other._indices));

    public bool Equals(IndexPath? other) =>
        other != null && _indices.AsSpan().SequenceEqual(other._indices);

    public override bool Equals(object? obj) => obj is IndexPath path && Equals(path);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (int index in _indices) hash.Add(index);
        return hash.ToHashCode();
    }

    public override string ToString() => _indices.Length == 0 ? "R" :
        "R." + string.Join(".", _indices.Select(i => i.ToString(CultureInfo.InvariantCulture)));

    internal IndexPath Append(int index) => new([.. _indices, index]);
    internal bool StartsWith(IndexPath prefix) => _indices.AsSpan().StartsWith(prefix._indices);
    internal IndexPath Replace(int position, int index)
    {
        int[] copy = (int[])_indices.Clone();
        copy[position] = index;
        return new(copy);
    }
}
