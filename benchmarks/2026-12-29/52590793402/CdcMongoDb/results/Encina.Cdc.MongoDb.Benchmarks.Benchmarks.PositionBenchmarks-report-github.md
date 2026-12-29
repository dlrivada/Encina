```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.35GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions |  71.744 ns | 25.308 ns | 1.3872 ns | 15.85 |    0.32 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   4.528 ns |  1.048 ns | 0.0575 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 319.119 ns | 92.774 ns | 5.0853 ns | 70.49 |    1.24 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 278.185 ns | 16.786 ns | 0.9201 ns | 61.45 |    0.69 | 0.0601 |    1008 B |       42.00 |
