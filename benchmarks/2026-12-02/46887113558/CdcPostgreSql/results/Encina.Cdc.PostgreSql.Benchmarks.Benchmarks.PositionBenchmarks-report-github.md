```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.81 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.866 ns | 0.2359 ns | 0.0129 ns |  0.51 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.633 ns | 1.2472 ns | 0.0684 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.831 ns | 0.5744 ns | 0.0315 ns |  1.21 |    0.01 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 7.180 ns | 1.2400 ns | 0.0680 ns |  1.27 |    0.02 | 0.0019 |      32 B |        1.33 |
