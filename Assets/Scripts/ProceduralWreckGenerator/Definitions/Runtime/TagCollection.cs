using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;

/// <summary>Immutable collection of normalized, unique string tags.</summary>
public sealed class TagCollection : IReadOnlyCollection<string>
{
    private readonly ReadOnlyCollection<string> _tags;

    public TagCollection(IEnumerable<string> tags)
    {
        if (tags == null)
            throw new ArgumentNullException(nameof(tags));

        var values = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (string tag in tags)
        {
            if (string.IsNullOrWhiteSpace(tag))
                throw new ArgumentException("Tags cannot be null or empty.", nameof(tags));

            string normalized = tag.Trim();
            if (!seen.Add(normalized))
                throw new ArgumentException("Tags cannot contain duplicates.", nameof(tags));

            values.Add(normalized);
        }

        _tags = values.AsReadOnly();
    }

    public int Count => _tags.Count;

    public bool Contains(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
            return false;

        string normalized = tag.Trim();
        foreach (string value in _tags)
        {
            if (StringComparer.Ordinal.Equals(value, normalized))
                return true;
        }
        return false;
    }

    public IEnumerator<string> GetEnumerator()
    {
        return _tags.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
