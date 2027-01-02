```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.33 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 101.610 ns | 18.2463 ns | 1.0001 ns | 20.44 |    0.19 | 0.0011 |      96 B |        4.00 |
| CreatePosition   |   4.970 ns |  0.4288 ns | 0.0235 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 421.630 ns | 44.9173 ns | 2.4621 ns | 84.83 |    0.55 | 0.0119 |    1024 B |       42.67 |
| ToBytes          | 390.352 ns | 34.3438 ns | 1.8825 ns | 78.54 |    0.46 | 0.0119 |    1008 B |       42.00 |
