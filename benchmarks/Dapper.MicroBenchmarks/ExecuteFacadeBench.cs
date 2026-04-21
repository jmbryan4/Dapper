using BenchmarkDotNet.Attributes;
using Microsoft.Data.Sqlite;

namespace Dapper.MicroBenchmarks;

/// <summary>
/// Baseline regression guard for Dapper's public Execute/Query facade methods.
/// Uses SQLite in-memory — no external database required.
///
/// Run before and after a code change to verify perf claims:
///   dotnet run -c Release -f net10.0 -- --filter "*ExecuteFacadeBench*"
///   dotnet run -c Release -f net8.0  -- --filter "*ExecuteFacadeBench*"
/// </summary>
[MemoryDiagnoser]
public class ExecuteFacadeBench
{
    private SqliteConnection _connection = null!;
    private readonly object _args = new { Id = 1, Name = "test" };

    [GlobalSetup]
    public void Setup()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
    }

    [GlobalCleanup]
    public void Cleanup() => _connection.Dispose();

    [Benchmark(Baseline = true)]
    public void Execute_NoParams() => _connection.Execute("select 1");

    [Benchmark]
    public void Execute_WithParams() => _connection.Execute("select @Id, @Name", _args);

    [Benchmark]
    public int QueryFirst_Scalar_NoParams() => _connection.QueryFirst<int>("select 1");

    [Benchmark]
    public int QueryFirst_Scalar_WithParams() => _connection.QueryFirst<int>("select @Id", _args);

    [Benchmark]
    public Post QueryFirst_Entity_WithParams()
        => _connection.QueryFirst<Post>("select @Id as Id, @Name as Name", _args);
}

public class Post
{
    public int Id { get; set; }
    public string? Name { get; set; }
}
