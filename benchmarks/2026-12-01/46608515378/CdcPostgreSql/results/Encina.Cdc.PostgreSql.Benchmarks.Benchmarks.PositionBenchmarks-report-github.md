```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.89 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions |  2.884 ns | 0.2111 ns | 0.0116 ns |  0.44 |    0.01 |      - |         - |        0.00 |
| CreatePosition   |  6.499 ns | 2.0569 ns | 0.1127 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        |  7.846 ns | 0.5092 ns | 0.0279 ns |  1.21 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 10.848 ns | 2.7230 ns | 0.1493 ns |  1.67 |    0.03 | 0.0019 |      32 B |        1.33 |
