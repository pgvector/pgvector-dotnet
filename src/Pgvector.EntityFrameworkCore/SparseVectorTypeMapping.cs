using Microsoft.EntityFrameworkCore.Storage;

namespace Pgvector.EntityFrameworkCore;

public sealed class SparseVectorTypeMapping : VectorTypeMapping
{
    public new static SparseVectorTypeMapping Default { get; } = new("sparsevec");

    internal SparseVectorTypeMapping(string storeType, int? size = null)
        : base(storeType, typeof(SparseVector), size) { }

    private SparseVectorTypeMapping(RelationalTypeMappingParameters parameters) : base(parameters) { }

    protected override RelationalTypeMapping Clone(RelationalTypeMappingParameters parameters)
        => new SparseVectorTypeMapping(parameters);
}
