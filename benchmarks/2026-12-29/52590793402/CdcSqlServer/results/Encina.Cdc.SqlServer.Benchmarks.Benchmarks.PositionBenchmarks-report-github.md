```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.65 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.498 ns | 0.1744 ns | 0.0096 ns |  0.53 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 4.692 ns | 0.2948 ns | 0.0162 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.657 ns | 2.7143 ns | 0.1488 ns |  1.42 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.495 ns | 0.1017 ns | 0.0056 ns |  1.17 |    0.00 | 0.0019 |      32 B |        1.33 |
