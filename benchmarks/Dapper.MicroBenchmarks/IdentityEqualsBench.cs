using System;
using System.Collections.Concurrent;
using System.Data;
using System.Linq;
using System.Reflection;
using BenchmarkDotNet.Attributes;
using Microsoft.Data.Sqlite;

namespace Dapper.MicroBenchmarks;

/// <summary>
/// Measures Identity.Equals: the fast-reject path (hash mismatch, the common case
/// in a ConcurrentDictionary bucket) is now gated on a precomputed hash comparison
/// before the full field-by-field check, and the method is marked AggressiveInlining.
///
/// Run:
///   dotnet run -c Release -f net10.0 -- --filter "*IdentityEqualsBench*"
///   dotnet run -c Release -f net8.0  -- --filter "*IdentityEqualsBench*"
/// </summary>
[MemoryDiagnoser]
public class IdentityEqualsBench
{
    private static readonly ConstructorInfo s_identityCtor =
        typeof(SqlMapper.Identity).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [typeof(string), typeof(CommandType?), typeof(IDbConnection), typeof(Type), typeof(Type)],
            null)!;

    private ConcurrentDictionary<SqlMapper.Identity, int> _cache = null!;
    private SqlMapper.Identity[] _probes = null!;

    private static SqlMapper.Identity MakeIdentity(string sql, IDbConnection conn)
        => (SqlMapper.Identity)s_identityCtor.Invoke([sql, (CommandType?)CommandType.Text, conn, typeof(int), null]);

    [GlobalSetup]
    public void Setup()
    {
        using var conn = new SqliteConnection("Data Source=:memory:");
        conn.Open();

        _cache = new ConcurrentDictionary<SqlMapper.Identity, int>();

        var identities = Enumerable.Range(0, 200)
            .Select(i => MakeIdentity($"SELECT * FROM T WHERE Id = @p{i}", conn))
            .ToArray();

        for (int i = 0; i < identities.Length; i++)
            _cache[identities[i]] = i;

        // 100 cache hits (equal identity, new object) + 100 misses (distinct SQL → distinct hash)
        _probes = identities
            .Take(100)
            .Select(id => MakeIdentity(id.Sql, conn))
            .Concat(Enumerable.Range(200, 100).Select(i =>
                MakeIdentity($"SELECT * FROM T WHERE Id = @miss{i}", conn)))
            .ToArray();
    }

    /// <summary>Probe 200 identities: 100 hits (Equals reaches the slow path) and 100 misses (fast-reject on hash).</summary>
    [Benchmark]
    public int CacheProbes()
    {
        int found = 0;
        foreach (var key in _probes)
        {
            if (_cache.TryGetValue(key, out _)) found++;
        }
        return found;
    }
}
