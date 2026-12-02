```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.76 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions |  78.712 ns | 31.786 ns | 1.7423 ns | 16.37 |    0.76 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   4.816 ns |  4.372 ns | 0.2397 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 335.279 ns | 38.244 ns | 2.0963 ns | 69.73 |    2.98 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 303.088 ns | 60.821 ns | 3.3338 ns | 63.03 |    2.74 | 0.0601 |    1008 B |       42.00 |
