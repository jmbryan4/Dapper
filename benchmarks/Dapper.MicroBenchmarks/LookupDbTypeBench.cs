using System;
using System.Data;
using BenchmarkDotNet.Attributes;

namespace Dapper.MicroBenchmarks;

/// <summary>
/// Measures LookupDbType / typeMap / typeHandlers read performance.
/// On net8+ these are backed by FrozenDictionary; on older TFMs by Dictionary.
///
/// Run:
///   dotnet run -c Release -f net10.0 -- --filter "*LookupDbTypeBench*"
///   dotnet run -c Release -f net8.0  -- --filter "*LookupDbTypeBench*"
/// </summary>
[MemoryDiagnoser]
public class LookupDbTypeBench
{
    // Representative spread of types that hit each branch of LookupDbType
    private static readonly Type[] Types =
    [
        typeof(int),
        typeof(string),
        typeof(Guid),
        typeof(DateTime),
        typeof(decimal),
        typeof(byte[]),
        typeof(bool),
        typeof(long),
        typeof(double),
        typeof(short),
        typeof(int?),
        typeof(Guid?),
        typeof(DateTime?),
        typeof(decimal?),
        typeof(bool?),
        typeof(float),
        typeof(char),
        typeof(object),
        typeof(DateTimeOffset),
        typeof(TimeSpan),
    ];

    [Benchmark(Baseline = true)]
    public DbType? LookupAllTypes()
    {
        DbType? last = null;
        foreach (var t in Types)
        {
#pragma warning disable CS0618
            last = SqlMapper.LookupDbType(t, "bench", false, out _);
#pragma warning restore CS0618
        }
        return last;
    }
}
