```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.82 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.868 ns | 0.1918 ns | 0.0105 ns |  0.53 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.457 ns | 1.3416 ns | 0.0735 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 8.157 ns | 2.0334 ns | 0.1115 ns |  1.50 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.936 ns | 1.6803 ns | 0.0921 ns |  1.27 |    0.02 | 0.0019 |      32 B |        1.33 |
