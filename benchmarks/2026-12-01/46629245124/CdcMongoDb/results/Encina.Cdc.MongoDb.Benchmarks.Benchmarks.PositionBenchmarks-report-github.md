```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.76 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 100.318 ns | 25.279 ns | 1.3856 ns | 14.82 |    0.29 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.772 ns |  2.275 ns | 0.1247 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 465.543 ns | 43.830 ns | 2.4025 ns | 68.76 |    1.14 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 434.329 ns | 56.656 ns | 3.1055 ns | 64.15 |    1.09 | 0.0601 |    1008 B |       42.00 |
