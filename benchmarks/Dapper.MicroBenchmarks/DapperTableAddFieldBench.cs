using System;
using System.Linq;
using System.Reflection;
using BenchmarkDotNet.Attributes;

namespace Dapper.MicroBenchmarks;

/// <summary>
/// Measures DapperTable.AddField: the ContainsKey+assign path was replaced with TryAdd on NET5+,
/// saving one hash probe per field in the success case.
///
/// Uses reflection to access the internal DapperTable/AddField since they are private.
///
/// Run:
///   dotnet run -c Release -f net10.0 -- --filter "*DapperTableAddFieldBench*"
///   dotnet run -c Release -f net8.0  -- --filter "*DapperTableAddFieldBench*"
/// </summary>
[MemoryDiagnoser]
public class DapperTableAddFieldBench
{
    private static readonly Type DapperTableType =
        typeof(SqlMapper).GetNestedType("DapperTable", BindingFlags.NonPublic)!;

    private static readonly MethodInfo AddFieldMethod =
        DapperTableType.GetMethod("AddField", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static readonly string[] ColumnNames5 = ["a", "b", "c", "d", "e"];
    private static readonly string[] ColumnNames20 = Enumerable.Range(1, 20).Select(i => $"col{i}").ToArray();
    private static readonly string[] ColumnNames50 = Enumerable.Range(1, 50).Select(i => $"field{i}").ToArray();

    private static object CreateTable(string[] seed)
    {
        return Activator.CreateInstance(DapperTableType, (object)seed)!;
    }

    [Benchmark(Baseline = true)]
    public void AddFields_5()
    {
        var table = CreateTable([]);
        foreach (var name in ColumnNames5) AddFieldMethod.Invoke(table, [name]);
    }

    [Benchmark]
    public void AddFields_20()
    {
        var table = CreateTable([]);
        foreach (var name in ColumnNames20) AddFieldMethod.Invoke(table, [name]);
    }

    [Benchmark]
    public void AddFields_50()
    {
        var table = CreateTable([]);
        foreach (var name in ColumnNames50) AddFieldMethod.Invoke(table, [name]);
    }
}
