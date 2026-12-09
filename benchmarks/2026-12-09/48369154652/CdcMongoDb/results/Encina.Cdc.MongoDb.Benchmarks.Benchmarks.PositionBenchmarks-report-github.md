```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 125.838 ns | 19.574 ns | 1.0729 ns | 16.14 |    0.20 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.796 ns |  1.657 ns | 0.0908 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 651.614 ns | 79.313 ns | 4.3474 ns | 83.60 |    0.97 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 650.413 ns | 70.907 ns | 3.8866 ns | 83.44 |    0.94 | 0.0601 |    1008 B |       42.00 |
