```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.917 ns | 0.1613 ns | 0.0088 ns |  0.49 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 3.873 ns | 0.6488 ns | 0.0356 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 5.052 ns | 0.9515 ns | 0.0522 ns |  1.30 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 4.960 ns | 2.4688 ns | 0.1353 ns |  1.28 |    0.03 | 0.0019 |      32 B |        1.33 |
