```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.52 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 100.216 ns |  4.884 ns | 0.2677 ns | 16.49 |    0.20 | 0.0011 |      96 B |        4.00 |
| CreatePosition   |   6.078 ns |  1.565 ns | 0.0858 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 457.301 ns | 32.452 ns | 1.7788 ns | 75.24 |    0.95 | 0.0119 |    1024 B |       42.67 |
| ToBytes          | 406.442 ns | 11.416 ns | 0.6257 ns | 66.87 |    0.82 | 0.0119 |    1008 B |       42.00 |
