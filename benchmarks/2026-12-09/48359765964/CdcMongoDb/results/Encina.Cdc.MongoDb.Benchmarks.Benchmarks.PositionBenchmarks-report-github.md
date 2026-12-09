```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 122.000 ns |   3.5379 ns | 0.1939 ns | 17.05 |    0.07 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.156 ns |   0.5794 ns | 0.0318 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 608.495 ns | 145.4035 ns | 7.9701 ns | 85.03 |    1.02 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 537.894 ns |  55.0438 ns | 3.0171 ns | 75.17 |    0.47 | 0.0601 |    1008 B |       42.00 |
