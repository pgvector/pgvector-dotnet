using System.Collections;

namespace Pgvector.Tests;

public class NpgsqlTests
{
    NpgsqlConnection conn;

    public NpgsqlTests()
    {
        var connString = "Host=localhost;Database=pgvector_dotnet_test";

        var dataSourceBuilder = new NpgsqlDataSourceBuilder(connString);
        dataSourceBuilder.UseVector();
        var dataSource = dataSourceBuilder.Build();

        conn = dataSource.OpenConnection();

        using (var cmd = new NpgsqlCommand("CREATE EXTENSION IF NOT EXISTS vector", conn))
        {
            cmd.ExecuteNonQuery();
        }

        conn.ReloadTypes();

        using (var cmd = new NpgsqlCommand("DROP TABLE IF EXISTS items", conn))
        {
            cmd.ExecuteNonQuery();
        }

        using (var cmd = new NpgsqlCommand("CREATE TABLE items (id serial PRIMARY KEY, embedding vector(3), half_embedding halfvec(3), binary_embedding bit(3), sparse_embedding sparsevec(3))", conn))
        {
            cmd.ExecuteNonQuery();
        }
    }

    ~NpgsqlTests()
    {
        conn.Close();
    }

    [Fact]
    public async Task Main()
    {
        await using (var cmd = new NpgsqlCommand("INSERT INTO items (embedding, half_embedding, binary_embedding, sparse_embedding) VALUES ($1, $2, $3, $4), ($5, $6, $7, $8), ($9, $10, $11, $12)", conn))
        {
            var embedding1 = new Vector(new float[] { 1, 1, 1 });
            var embedding2 = new Vector(new float[] { 2, 2, 2 });
            var embedding3 = new Vector(new float[] { 1, 1, 2 });
            var halfEmbedding1 = new HalfVector(new Half[] { (Half)1, (Half)1, (Half)1 });
            var halfEmbedding2 = new HalfVector(new Half[] { (Half)2, (Half)2, (Half)2 });
            var halfEmbedding3 = new HalfVector(new Half[] { (Half)1, (Half)1, (Half)2 });
            var binaryEmbedding1 = new BitArray(new bool[] { false, false, false });
            var binaryEmbedding2 = new BitArray(new bool[] { true, false, true });
            var binaryEmbedding3 = new BitArray(new bool[] { true, true, true });
            var sparseEmbedding1 = new SparseVector(new float[] { 1, 1, 1 });
            var sparseEmbedding2 = new SparseVector(new float[] { 2, 2, 2 });
            var sparseEmbedding3 = new SparseVector(new float[] { 1, 1, 2 });
            cmd.Parameters.AddWithValue(embedding1);
            cmd.Parameters.AddWithValue(halfEmbedding1);
            cmd.Parameters.AddWithValue(binaryEmbedding1);
            cmd.Parameters.AddWithValue(sparseEmbedding1);
            cmd.Parameters.AddWithValue(embedding2);
            cmd.Parameters.AddWithValue(halfEmbedding2);
            cmd.Parameters.AddWithValue(binaryEmbedding2);
            cmd.Parameters.AddWithValue(sparseEmbedding2);
            cmd.Parameters.AddWithValue(embedding3);
            cmd.Parameters.AddWithValue(halfEmbedding3);
            cmd.Parameters.AddWithValue(binaryEmbedding3);
            cmd.Parameters.AddWithValue(sparseEmbedding3);
            await cmd.ExecuteNonQueryAsync();
        }

        await using (var cmd = new NpgsqlCommand("SELECT * FROM items ORDER BY embedding <-> $1 LIMIT 5", conn))
        {
            var embedding = new Vector(new float[] { 1, 1, 1 });
            cmd.Parameters.AddWithValue(embedding);

            await using (var reader = await cmd.ExecuteReaderAsync())
            {
                var ids = new List<int>();
                var embeddings = new List<Vector>();
                var halfEmbeddings = new List<HalfVector>();
                var binaryEmbeddings = new List<BitArray>();
                var sparseEmbeddings = new List<SparseVector>();

                while (await reader.ReadAsync())
                {
                    ids.Add((int)reader.GetValue(0));
                    embeddings.Add((Vector)reader.GetValue(1));
                    halfEmbeddings.Add((HalfVector)reader.GetValue(2));
                    binaryEmbeddings.Add((BitArray)reader.GetValue(3));
                    sparseEmbeddings.Add((SparseVector)reader.GetValue(4));
                }

                Assert.Equal(new int[] { 1, 3, 2 }, ids.ToArray());
                Assert.Equal(new float[] { 1, 1, 1 }, embeddings[0].ToArray());
                Assert.Equal(new float[] { 1, 1, 2 }, embeddings[1].ToArray());
                Assert.Equal(new float[] { 2, 2, 2 }, embeddings[2].ToArray());
                Assert.Equal(new Half[] { (Half)1, (Half)1, (Half)1 }, halfEmbeddings[0].ToArray());
                Assert.Equal(new Half[] { (Half)1, (Half)1, (Half)2 }, halfEmbeddings[1].ToArray());
                Assert.Equal(new Half[] { (Half)2, (Half)2, (Half)2 }, halfEmbeddings[2].ToArray());
                Assert.Equal(new BitArray(new bool[] { false, false, false }), binaryEmbeddings[0]);
                Assert.Equal(new BitArray(new bool[] { true, true, true }), binaryEmbeddings[1]);
                Assert.Equal(new BitArray(new bool[] { true, false, true }), binaryEmbeddings[2]);
                Assert.Equal(new float[] { 1, 1, 1 }, sparseEmbeddings[0].ToArray());
                Assert.Equal(new float[] { 1, 1, 2 }, sparseEmbeddings[1].ToArray());
                Assert.Equal(new float[] { 2, 2, 2 }, sparseEmbeddings[2].ToArray());
            }
        }

        await using (var cmd = new NpgsqlCommand("CREATE INDEX ON items USING ivfflat (embedding vector_l2_ops) WITH (lists = 100)", conn))
        {
            await cmd.ExecuteNonQueryAsync();
        }
    }

    [Fact]
    public void CopyBinary()
    {
        var embedding = new Vector(new float[] { 1, 1, 1 });
        var halfEmbedding = new HalfVector(new Half[] { (Half)1, (Half)2, (Half)3 });
        var sparseEmbedding = new SparseVector(new float[] { 1, 2, 3 });

        using (var writer = conn.BeginBinaryImport("COPY items (embedding, half_embedding, sparse_embedding) FROM STDIN WITH (FORMAT BINARY)"))
        {
            writer.StartRow();
            writer.Write(embedding);
            writer.Write(halfEmbedding);
            writer.Write(sparseEmbedding);
            writer.Complete();
        }

        using (var reader = conn.BeginBinaryExport("COPY items (embedding, half_embedding, sparse_embedding) TO STDOUT (FORMAT BINARY)"))
        {
            Assert.Equal(3, reader.StartRow());
            Assert.Equal(embedding, reader.Read<Vector>());
            Assert.Equal(halfEmbedding, reader.Read<HalfVector>());
            Assert.Equal(sparseEmbedding, reader.Read<SparseVector>());
            Assert.Equal(-1, reader.StartRow());
        }
    }

    [Fact]
    public async Task CopyBinaryAsync()
    {
        var embedding = new Vector(new float[] { 1, 1, 1 });
        var halfEmbedding = new HalfVector(new Half[] { (Half)1, (Half)2, (Half)3 });
        var sparseEmbedding = new SparseVector(new float[] { 1, 2, 3 });

        await using (var writer = await conn.BeginBinaryImportAsync("COPY items (embedding, half_embedding, sparse_embedding) FROM STDIN WITH (FORMAT BINARY)"))
        {
            await writer.StartRowAsync();
            await writer.WriteAsync(embedding);
            await writer.WriteAsync(halfEmbedding);
            await writer.WriteAsync(sparseEmbedding);
            await writer.CompleteAsync();
        }

        await using (var reader = await conn.BeginBinaryExportAsync("COPY items (embedding, half_embedding, sparse_embedding) TO STDOUT (FORMAT BINARY)"))
        {
            Assert.Equal(3, await reader.StartRowAsync());
            Assert.Equal(embedding, await reader.ReadAsync<Vector>());
            Assert.Equal(halfEmbedding, await reader.ReadAsync<HalfVector>());
            Assert.Equal(sparseEmbedding, await reader.ReadAsync<SparseVector>());
            Assert.Equal(-1, await reader.StartRowAsync());
        }
    }

    [Fact]
    public void VectorMaxDimensions()
    {
        using (var cmd = new NpgsqlCommand("SELECT $1", conn))
        {
            var embedding = new Vector(new float[16000]);
            cmd.Parameters.AddWithValue(embedding);

            using (var reader = cmd.ExecuteReader())
            {
                reader.Read();
                Assert.Equal(embedding, ((Vector)reader.GetValue(0)));
            }
        }
    }

    [Theory]
    [InlineData(32768)]
    [InlineData(65536)]
    public void VectorTooManyDimensions(int dimensions)
    {
        using var transaction = conn.BeginTransaction();
        using var cmd = new NpgsqlCommand("SELECT $1", conn);
        cmd.Parameters.AddWithValue(new Vector(new float[dimensions]));
        var exception = Assert.Throws<InvalidCastException>(() => cmd.ExecuteReader());
        Assert.IsType<OverflowException>(exception.InnerException);

        using var check = new NpgsqlCommand("SELECT 1", conn);
        Assert.Equal(1, check.ExecuteScalar());
    }

    [Theory]
    [InlineData(32768)]
    [InlineData(65536)]
    public async Task HalfVectorTooManyDimensions(int dimensions)
    {
        await using var transaction = await conn.BeginTransactionAsync();
        await using var cmd = new NpgsqlCommand("SELECT $1", conn);
        cmd.Parameters.AddWithValue(new HalfVector(new Half[dimensions]));
        var exception = await Assert.ThrowsAsync<InvalidCastException>(() => cmd.ExecuteReaderAsync());
        Assert.IsType<OverflowException>(exception.InnerException);

        await using var check = new NpgsqlCommand("SELECT 1", conn);
        Assert.Equal(1, await check.ExecuteScalarAsync());
    }
}
