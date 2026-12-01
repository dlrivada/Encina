```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.85 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.499 ns | 0.1520 ns | 0.0083 ns |  0.51 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 4.901 ns | 0.2547 ns | 0.0140 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.100 ns | 2.8034 ns | 0.1537 ns |  1.24 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.428 ns | 0.2706 ns | 0.0148 ns |  1.31 |    0.00 | 0.0019 |      32 B |        1.33 |
