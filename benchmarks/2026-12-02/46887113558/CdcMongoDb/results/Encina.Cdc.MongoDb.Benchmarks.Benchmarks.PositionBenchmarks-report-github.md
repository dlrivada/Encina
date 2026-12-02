```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.52 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 100.768 ns | 15.4081 ns | 0.8446 ns | 20.95 |    0.15 | 0.0011 |      96 B |        4.00 |
| CreatePosition   |   4.809 ns |  0.1261 ns | 0.0069 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 437.621 ns | 83.4821 ns | 4.5759 ns | 90.99 |    0.83 | 0.0119 |    1024 B |       42.67 |
| ToBytes          | 387.794 ns | 45.1710 ns | 2.4760 ns | 80.63 |    0.46 | 0.0119 |    1008 B |       42.00 |
