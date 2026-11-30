```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.75 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions |  73.962 ns |  31.592 ns |  1.7317 ns | 16.83 |    0.58 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   4.399 ns |   2.600 ns |  0.1425 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 328.694 ns | 188.690 ns | 10.3427 ns | 74.78 |    2.92 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 285.906 ns |  50.470 ns |  2.7664 ns | 65.04 |    1.90 | 0.0601 |    1008 B |       42.00 |
