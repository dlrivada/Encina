```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.78 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 120.233 ns |  4.939 ns | 0.2707 ns | 16.45 |    0.53 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.316 ns |  4.877 ns | 0.2673 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 673.613 ns | 54.380 ns | 2.9808 ns | 92.16 |    2.99 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 604.633 ns | 93.150 ns | 5.1059 ns | 82.73 |    2.73 | 0.0601 |    1008 B |       42.00 |
