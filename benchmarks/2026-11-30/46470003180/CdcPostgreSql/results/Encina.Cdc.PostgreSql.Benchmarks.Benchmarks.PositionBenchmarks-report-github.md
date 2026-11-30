```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.501 ns | 0.2021 ns | 0.0111 ns |  0.49 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.128 ns | 2.9980 ns | 0.1643 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.499 ns | 2.0633 ns | 0.1131 ns |  1.27 |    0.04 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.494 ns | 0.2025 ns | 0.0111 ns |  1.27 |    0.04 | 0.0019 |      32 B |        1.33 |
