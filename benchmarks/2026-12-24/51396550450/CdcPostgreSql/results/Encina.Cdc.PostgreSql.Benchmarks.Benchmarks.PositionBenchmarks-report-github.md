```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.871 ns | 0.2190 ns | 0.0120 ns |  0.50 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.696 ns | 2.7703 ns | 0.1519 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.537 ns | 0.4993 ns | 0.0274 ns |  1.32 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 7.594 ns | 3.2851 ns | 0.1801 ns |  1.33 |    0.04 | 0.0019 |      32 B |        1.33 |
