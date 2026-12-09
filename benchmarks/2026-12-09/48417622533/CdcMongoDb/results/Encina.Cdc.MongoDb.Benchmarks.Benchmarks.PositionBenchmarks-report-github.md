```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 102.124 ns |  3.3149 ns | 0.1817 ns | 16.96 |    0.04 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.020 ns |  0.1840 ns | 0.0101 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 445.758 ns | 36.7042 ns | 2.0119 ns | 74.04 |    0.31 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 411.938 ns | 85.9747 ns | 4.7126 ns | 68.43 |    0.69 | 0.0601 |    1008 B |       42.00 |
