```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 122.121 ns | 27.154 ns | 1.4884 ns | 15.94 |    0.28 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.663 ns |  2.320 ns | 0.1272 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 620.895 ns | 26.668 ns | 1.4618 ns | 81.04 |    1.18 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 582.431 ns | 91.658 ns | 5.0241 ns | 76.02 |    1.23 | 0.0601 |    1008 B |       42.00 |
