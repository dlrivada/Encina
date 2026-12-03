```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.89 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 3.022 ns | 0.2803 ns | 0.0154 ns |  0.39 |      - |         - |        0.00 |
| CreatePosition   | 7.673 ns | 0.4708 ns | 0.0258 ns |  1.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 7.830 ns | 0.0731 ns | 0.0040 ns |  1.02 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 9.851 ns | 1.3825 ns | 0.0758 ns |  1.28 | 0.0004 |      32 B |        1.33 |
