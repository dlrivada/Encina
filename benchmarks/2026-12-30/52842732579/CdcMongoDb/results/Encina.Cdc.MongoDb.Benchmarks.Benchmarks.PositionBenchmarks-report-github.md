```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 122.668 ns | 49.6492 ns | 2.7214 ns | 16.11 |    0.32 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.615 ns |  0.7474 ns | 0.0410 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 624.198 ns | 29.3473 ns | 1.6086 ns | 81.97 |    0.42 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 560.478 ns | 69.8505 ns | 3.8287 ns | 73.61 |    0.55 | 0.0601 |    1008 B |       42.00 |
