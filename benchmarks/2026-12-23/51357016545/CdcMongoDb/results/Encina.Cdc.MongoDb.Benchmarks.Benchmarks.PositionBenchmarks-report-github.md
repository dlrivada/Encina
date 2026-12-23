```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 120.059 ns |   1.4631 ns | 0.0802 ns | 16.48 |    0.05 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.285 ns |   0.4878 ns | 0.0267 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 600.298 ns | 119.9078 ns | 6.5725 ns | 82.41 |    0.82 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 557.655 ns |  38.0587 ns | 2.0861 ns | 76.55 |    0.35 | 0.0601 |    1008 B |       42.00 |
