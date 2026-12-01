```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.78 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 3.136 ns | 0.0830 ns | 0.0045 ns |  0.45 |      - |         - |        0.00 |
| CreatePosition   | 6.933 ns | 0.3536 ns | 0.0194 ns |  1.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 8.881 ns | 0.3339 ns | 0.0183 ns |  1.28 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 9.993 ns | 1.5060 ns | 0.0826 ns |  1.44 | 0.0004 |      32 B |        1.33 |
