```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.32 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions |  75.370 ns | 0.5771 ns | 0.8459 ns | 15.18 |    0.63 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   4.972 ns | 0.1354 ns | 0.2026 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 362.426 ns | 4.8798 ns | 7.1528 ns | 73.01 |    3.23 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 313.075 ns | 5.6426 ns | 8.2709 ns | 63.07 |    2.99 | 0.0601 |    1008 B |       42.00 |
