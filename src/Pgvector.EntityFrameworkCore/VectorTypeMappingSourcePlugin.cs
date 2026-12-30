using Microsoft.EntityFrameworkCore.Storage;

namespace Pgvector.EntityFrameworkCore;

public class VectorTypeMappingSourcePlugin : IRelationalTypeMappingSourcePlugin
{
    public RelationalTypeMapping? FindMapping(in RelationalTypeMappingInfo mappingInfo)
    {
        // for scaffolding
        if (mappingInfo.ClrType == null)
        {
            return (mappingInfo.StoreTypeNameBase ?? mappingInfo.StoreTypeName) switch
            {
                "vector" => new VectorTypeMapping(mappingInfo.StoreTypeName ?? "vector", typeof(Vector), mappingInfo.Size),
                "halfvec" => new HalfVectorTypeMapping(mappingInfo.StoreTypeName ?? "halfvec", mappingInfo.Size),
                "sparsevec" => new SparseVectorTypeMapping(mappingInfo.StoreTypeName ?? "sparsevec", mappingInfo.Size),
                _ => null,
            };
        }

        // for entities
        return mappingInfo.ClrType switch
        {
            var t when t == typeof(Vector) => new VectorTypeMapping(mappingInfo.StoreTypeName ?? "vector", typeof(Vector), mappingInfo.Size),
            var t when t == typeof(HalfVector) => new HalfVectorTypeMapping(mappingInfo.StoreTypeName ?? "halfvec", mappingInfo.Size),
            var t when t == typeof(SparseVector) => new SparseVectorTypeMapping(mappingInfo.StoreTypeName ?? "sparsevec", mappingInfo.Size),
            _ => null,
        };
    }
}
