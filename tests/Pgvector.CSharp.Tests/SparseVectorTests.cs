using Pgvector;

namespace Pgvector.Tests;

public class SparseVectorTests
{
    [Fact]
    public void StringConstructor()
    {
        var v = new SparseVector("{1:1,3:2,5:3}/6");
        Assert.Equal("{1:1,3:2,5:3}/6", v.ToString());
        Assert.Equal(new float[] { 1, 0, 2, 0, 3, 0 }, v.ToArray());
        Assert.Equal(6, v.Dimensions);
        Assert.Equal(new int[] { 0, 2, 4 }, v.Indices.ToArray());
        Assert.Equal(new float[] { 1, 2, 3 }, v.Values.ToArray());
    }

    [Fact]
    public void StringConstructorZeroElements()
    {
        var v = new SparseVector("{}/6");
        Assert.Equal("{}/6", v.ToString());
    }

    [Fact]
    public void StringConstructorEmptyString()
    {
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector(""));
        Assert.Equal("malformed sparsevec literal", exception.Message);
    }

    [Fact]
    public void StringConstructorLowIndex()
    {
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector("{0:0}/1"));
        Assert.Equal("index out of bounds", exception.Message);
    }

    [Fact]
    public void StringConstructorHighIndex()
    {
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector("{2:0}/1"));
        Assert.Equal("index out of bounds", exception.Message);
    }

    [Fact]
    public void StringConstructorOutOfOrderIndex()
    {
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector("{2:1,1:1}/2"));
        Assert.Equal("index out of order", exception.Message);
    }

    [Fact]
    public void StringConstructorDuplicateIndex()
    {
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector("{1:1,1:1}/1"));
        Assert.Equal("duplicate index", exception.Message);
    }

    [Fact]
    public void StringConstructorZeroValue()
    {
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector("{1:0}/1"));
        Assert.Equal("zero value", exception.Message);
    }

    [Fact]
    public void StringConstructorNegativeDimensions()
    {
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector("{}/-1"));
        Assert.Equal("negative dimensions", exception.Message);
    }

    [Fact]
    public void ArrayConstructor()
    {
        var v = new SparseVector(new float[] { 1, 0, 2, 0, 3, 0 });
        Assert.Equal(new float[] { 1, 0, 2, 0, 3, 0 }, v.ToArray());
        Assert.Equal(6, v.Dimensions);
        Assert.Equal(new int[] { 0, 2, 4 }, v.Indices.ToArray());
        Assert.Equal(new float[] { 1, 2, 3 }, v.Values.ToArray());
    }

    [Fact]
    public void DictionaryConstructor()
    {
        var dictionary = new Dictionary<int, float>();
        dictionary.Add(2, 2);
        dictionary.Add(4, 3);
        dictionary.Add(0, 1);
        dictionary.Add(3, 0);
        var v = new SparseVector(dictionary, 6);
        Assert.Equal(new float[] { 1, 0, 2, 0, 3, 0 }, v.ToArray());
        Assert.Equal(6, v.Dimensions);
        Assert.Equal(new int[] { 0, 2, 4 }, v.Indices.ToArray());
        Assert.Equal(new float[] { 1, 2, 3 }, v.Values.ToArray());
    }

    [Fact]
    public void DictionaryConstructorLowIndex()
    {
        var dictionary = new Dictionary<int, float>();
        dictionary.Add(-1, 0);
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector(dictionary, 1));
        Assert.Equal("index out of bounds", exception.Message);
    }

    [Fact]
    public void DictionaryConstructorHighIndex()
    {
        var dictionary = new Dictionary<int, float>();
        dictionary.Add(2, 0);
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector(dictionary, 1));
        Assert.Equal("index out of bounds", exception.Message);
    }

    [Fact]
    public void DictionaryConstructorNegativeDimensions()
    {
        var dictionary = new Dictionary<int, float>();
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector(dictionary, -1));
        Assert.Equal("negative dimensions", exception.Message);
    }

    [Fact]
    public void PartsConstructor()
    {
        var v = new SparseVector(6, new int[] { 0, 2, 4 }, new float[] { 1, 2, 3 });
        Assert.Equal(new float[] { 1, 0, 2, 0, 3, 0 }, v.ToArray());
    }

    [Fact]
    public void PartsConstructorNegativeIndex()
    {
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector(0, new int[] { -1 }, new float[] { 1 }));
        Assert.Equal("index out of bounds", exception.Message);
    }

    [Fact]
    public void PartsConstructorOutOfOrderIndex()
    {
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector(2, new int[] { 1, 0 }, new float[] { 1, 1 }));
        Assert.Equal("index out of order", exception.Message);
    }

    [Fact]
    public void PartsConstructorDuplicateIndex()
    {
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector(1, new int[] { 0, 0 }, new float[] { 1, 1 }));
        Assert.Equal("duplicate index", exception.Message);
    }

    [Fact]
    public void PartsConstructorZeroValue()
    {
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector(1, new int[] { 0 }, new float[] { 0 }));
        Assert.Equal("zero value", exception.Message);
    }

    [Fact]
    public void PartsConstructorNegativeDimensions()
    {
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector(-1, new int[] { }, new float[] { }));
        Assert.Equal("negative dimensions", exception.Message);
    }

    [Fact]
    public void PartsConstructorDifferentLengths()
    {
        var exception = Assert.Throws<ArgumentException>(() => new SparseVector(6, new int[] { 0 }, new float[] { }));
        Assert.Equal("indices and values must be the same length", exception.Message);
    }

    [Fact]
    public void Equal()
    {
        var a = new SparseVector(new float[] { 1, 1, 1 });
        var b = new SparseVector(new float[] { 1, 1, 1 });
        var c = new SparseVector(new float[] { 1, 2, 3 });

        Assert.Equal(a, b);
        Assert.NotEqual(a, c);

        Assert.True(a == b);
        Assert.False(a == c);

        Assert.False(a != b);
        Assert.True(a != c);

        Assert.False(a == null);
        Assert.False(null == a);
        Assert.True((Vector?)null == null);
    }
}
