```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.81 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.875 ns | 0.1361 ns | 0.0075 ns |  0.52 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.497 ns | 2.9197 ns | 0.1600 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.055 ns | 1.8854 ns | 0.1033 ns |  1.28 |    0.04 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.725 ns | 1.8201 ns | 0.0998 ns |  1.22 |    0.03 | 0.0019 |      32 B |        1.33 |
