```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.63 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.493 ns | 0.0147 ns | 0.0008 ns |  0.49 |    0.02 |      - |         - |        0.00 |
| CreatePosition   | 5.139 ns | 3.4338 ns | 0.1882 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.367 ns | 2.7200 ns | 0.1491 ns |  1.24 |    0.05 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.272 ns | 1.2696 ns | 0.0696 ns |  1.03 |    0.04 | 0.0019 |      32 B |        1.33 |
