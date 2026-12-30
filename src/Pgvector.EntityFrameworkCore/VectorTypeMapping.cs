using Microsoft.EntityFrameworkCore.Storage;
using Npgsql.EntityFrameworkCore.PostgreSQL.Storage.Internal.Mapping;
using NpgsqlTypes;
using System.Linq.Expressions;

namespace Pgvector.EntityFrameworkCore;

public class VectorTypeMapping : RelationalTypeMapping
{
    public static VectorTypeMapping Default { get; } = new("vector", typeof(Vector));

    public VectorTypeMapping(string storeType, Type clrType, int? size = null)
        : this(
            new RelationalTypeMappingParameters(
                new CoreTypeMappingParameters(clrType),
                storeType,
                StoreTypePostfix.Size,
                size: size,
                fixedLength: size is not null))
    {
    }

    protected VectorTypeMapping(RelationalTypeMappingParameters parameters) : base(parameters) { }

    public override Expression GenerateCodeLiteral(object value)
        => Expression.New(ClrType.GetConstructor([typeof(string)])!, Expression.Constant(value.ToString()));

    protected override RelationalTypeMapping Clone(RelationalTypeMappingParameters parameters)
        => new VectorTypeMapping(parameters);

    protected override string GenerateNonNullSqlLiteral(object value)
        => $"{StringTypeMapping.Default.GenerateSqlLiteral(value.ToString())}::{StoreType}";
}
