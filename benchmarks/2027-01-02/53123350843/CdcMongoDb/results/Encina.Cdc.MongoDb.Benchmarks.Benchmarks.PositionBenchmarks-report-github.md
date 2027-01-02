```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.94 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 105.918 ns |   4.6398 ns |  0.2543 ns | 17.59 |    0.09 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.022 ns |   0.6090 ns |  0.0334 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 462.246 ns |  82.7144 ns |  4.5339 ns | 76.76 |    0.75 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 424.524 ns | 239.1750 ns | 13.1100 ns | 70.50 |    1.92 | 0.0601 |    1008 B |       42.00 |
