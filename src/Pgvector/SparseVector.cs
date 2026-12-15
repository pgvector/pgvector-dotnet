using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Pgvector;

public class SparseVector
{
    public int Dimensions { get; }
    public ReadOnlyMemory<int> Indices { get; }
    public ReadOnlyMemory<float> Values { get; }

    public SparseVector(int dimensions, ReadOnlyMemory<int> indices, ReadOnlyMemory<float> values)
    {
        if (indices.Length != values.Length)
            throw new ArgumentException("indices and values must be the same length");

        Dimensions = dimensions;
        Indices = indices;
        Values = values;
        Validate();
    }

    public SparseVector(ReadOnlyMemory<float> v)
    {
        var dense = v.Span;
        var count = 0;
        var capacity = 0;

        for (var i = 0; i < dense.Length; i++)
            capacity += Convert.ToInt32(dense[i] != 0);

        var indices = new int[capacity];
        var values = new float[capacity];

        for (var i = 0; i < dense.Length; i++)
        {
            if (dense[i] != 0)
            {
                indices[count] = i;
                values[count] = dense[i];
                count++;
            }
        }

        Dimensions = v.Length;
        Indices = indices;
        Values = values;
    }

    public SparseVector(IDictionary<int, float> dictionary, int dimensions)
    {
        if (dimensions < 0)
            throw new ArgumentException("negative dimensions");

        var count = 0;
        var capacity = dictionary.Count;
        var indices = new int[capacity];
        var values = new float[capacity];

        foreach (var e in dictionary)
        {
            var index = e.Key;

            if (index < 0 || index >= dimensions)
                throw new ArgumentException("index out of bounds");

            if (e.Value != 0)
            {
                indices[count] = index;
                values[count] = e.Value;
                count++;
            }
        }

        Array.Sort(indices, values, 0, count);

        Dimensions = dimensions;
        Indices = new ReadOnlyMemory<int>(indices, 0, count);
        Values = new ReadOnlyMemory<float>(values, 0, count);
    }

    public SparseVector(string s)
    {
        var parts = s.Split(['/'], 2);
        if (parts.Length != 2 || parts[0].Length < 2 || parts[0][0] != '{' || parts[0][parts[0].Length - 1] != '}')
            throw new ArgumentException("malformed sparsevec literal");

        var elements = parts[0].Length == 2 ? [] : parts[0].Substring(1, parts[0].Length - 2).Split(',');
        var nnz = elements.Length;
        var indices = new int[nnz];
        var values = new float[nnz];

        for (int i = 0; i < nnz; i++)
        {
            var ep = elements[i].Split([':'], 2);
            if (ep.Length != 2)
                throw new ArgumentException("malformed sparsevec literal");

            indices[i] = Int32.Parse(ep[0], CultureInfo.InvariantCulture) - 1;
            values[i] = float.Parse(ep[1], CultureInfo.InvariantCulture);
        }

        Dimensions = Int32.Parse(parts[1], CultureInfo.InvariantCulture);
        Indices = indices;
        Values = values;
        Validate();
    }

    public override string ToString()
    {
        var elements = Indices.ToArray().Zip(Values.ToArray(), (i, v) => string.Concat((i + 1).ToString(CultureInfo.InvariantCulture), ":", v.ToString(CultureInfo.InvariantCulture)));
        return string.Concat("{", string.Join(",", elements), "}/", Dimensions);
    }

    public float[] ToArray()
    {
        var result = new float[Dimensions];
        var indices = Indices.Span;
        var values = Values.Span;

        for (var i = 0; i < indices.Length; i++)
            result[indices[i]] = values[i];

        return result;
    }

    public bool Equals(SparseVector? other)
        => other is not null && Dimensions == other.Dimensions && Indices.Span.SequenceEqual(other.Indices.Span) && Values.Span.SequenceEqual(other.Values.Span);

    public override bool Equals(object? obj)
        => obj is SparseVector vector && Equals(vector);

    public static bool operator ==(SparseVector? x, SparseVector? y)
        => (x is null && y is null) || (x is not null && x.Equals(y));

    public static bool operator !=(SparseVector? x, SparseVector? y) => !(x == y);

    public override int GetHashCode()
    {
        var hashCode = new HashCode();

        hashCode.Add(Dimensions);

        var indices = Indices.Span;
        for (var i = 0; i < indices.Length; i++)
            hashCode.Add(indices[i]);

        var values = Values.Span;
        for (var i = 0; i < values.Length; i++)
            hashCode.Add(values[i]);

        return hashCode.ToHashCode();
    }

    private void Validate()
    {
        if (Dimensions < 0)
            throw new ArgumentException("negative dimensions");

        var indices = Indices.Span;
        for (var i = 0; i < indices.Length; i++)
        {
            if (indices[i] < 0 || indices[i] >= Dimensions)
                throw new ArgumentException("index out of bounds");
        }

        for (var i = 0; i < indices.Length - 1; i++)
        {
            if (indices[i] >= indices[i + 1])
            {
                if (indices[i] == indices[i + 1])
                    throw new ArgumentException("duplicate index");
                else
                    throw new ArgumentException("index out of order");
            }
        }

        var values = Values.Span;
        for (var i = 0; i < values.Length; i++)
        {
            if (values[i] == 0)
                throw new ArgumentException("zero value");
        }
    }
}
