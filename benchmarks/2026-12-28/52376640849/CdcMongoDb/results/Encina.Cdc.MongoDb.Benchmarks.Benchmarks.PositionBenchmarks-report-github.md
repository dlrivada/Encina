```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.35GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions |  74.868 ns | 76.915 ns | 4.2160 ns | 16.20 |    0.89 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   4.624 ns |  2.491 ns | 0.1365 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 339.587 ns | 23.632 ns | 1.2954 ns | 73.48 |    1.88 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 273.255 ns | 39.728 ns | 2.1776 ns | 59.12 |    1.55 | 0.0601 |    1008 B |       42.00 |
