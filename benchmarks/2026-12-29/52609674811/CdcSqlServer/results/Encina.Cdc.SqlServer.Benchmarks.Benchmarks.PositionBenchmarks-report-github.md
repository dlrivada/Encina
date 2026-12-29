```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.58 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.942 ns | 0.3256 ns | 0.0178 ns |  0.48 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 4.046 ns | 1.5965 ns | 0.0875 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 5.472 ns | 3.3437 ns | 0.1833 ns |  1.35 |    0.05 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 3.981 ns | 0.9650 ns | 0.0529 ns |  0.98 |    0.02 | 0.0019 |      32 B |        1.33 |
