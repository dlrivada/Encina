```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.403 ns | 0.0615 ns | 0.0034 ns |  0.42 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.695 ns | 2.6374 ns | 0.1446 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 7.120 ns | 2.2744 ns | 0.1247 ns |  1.25 |    0.03 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 7.246 ns | 4.6106 ns | 0.2527 ns |  1.27 |    0.05 | 0.0004 |      32 B |        1.33 |
