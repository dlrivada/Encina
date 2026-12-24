```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.872 ns | 0.1778 ns | 0.0097 ns |  0.45 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 6.321 ns | 0.1560 ns | 0.0086 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 8.155 ns | 1.2000 ns | 0.0658 ns |  1.29 |    0.01 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.751 ns | 5.1361 ns | 0.2815 ns |  1.07 |    0.04 | 0.0019 |      32 B |        1.33 |
