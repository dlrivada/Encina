```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.54GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions |  68.882 ns |   7.786 ns | 0.4268 ns | 14.64 |    0.38 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   4.708 ns |   2.478 ns | 0.1358 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 314.398 ns | 141.561 ns | 7.7594 ns | 66.82 |    2.21 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 262.219 ns |  21.478 ns | 1.1773 ns | 55.73 |    1.42 | 0.0601 |    1008 B |       42.00 |
