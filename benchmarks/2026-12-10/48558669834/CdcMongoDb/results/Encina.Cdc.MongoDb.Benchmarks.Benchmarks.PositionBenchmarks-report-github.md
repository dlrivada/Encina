```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.41 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 121.445 ns |   3.855 ns | 0.2113 ns | 16.82 |    0.14 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.221 ns |   1.282 ns | 0.0703 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 604.377 ns | 154.950 ns | 8.4933 ns | 83.70 |    1.24 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 539.670 ns |  48.156 ns | 2.6396 ns | 74.74 |    0.71 | 0.0601 |    1008 B |       42.00 |
