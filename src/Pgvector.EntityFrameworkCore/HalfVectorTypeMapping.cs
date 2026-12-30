using Microsoft.EntityFrameworkCore.Storage;

namespace Pgvector.EntityFrameworkCore;

public sealed class HalfVectorTypeMapping : VectorTypeMapping
{
    public new static HalfVectorTypeMapping Default { get; } = new("halfvec");

    internal HalfVectorTypeMapping(string storeType, int? size = null)
        : base(storeType, typeof(HalfVector), size) { }

    private HalfVectorTypeMapping(RelationalTypeMappingParameters parameters) : base(parameters) { }

    protected override RelationalTypeMapping Clone(RelationalTypeMappingParameters parameters)
        => new HalfVectorTypeMapping(parameters);
}
