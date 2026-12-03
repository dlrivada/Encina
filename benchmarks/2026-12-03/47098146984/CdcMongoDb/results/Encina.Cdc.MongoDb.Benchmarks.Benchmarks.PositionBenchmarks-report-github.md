```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.75 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions |  77.266 ns |   7.393 ns |  0.4052 ns | 15.18 |    0.38 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   5.092 ns |   2.680 ns |  0.1469 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 386.536 ns | 535.472 ns | 29.3510 ns | 75.95 |    5.34 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 332.759 ns | 216.635 ns | 11.8745 ns | 65.38 |    2.59 | 0.0601 |    1008 B |       42.00 |
