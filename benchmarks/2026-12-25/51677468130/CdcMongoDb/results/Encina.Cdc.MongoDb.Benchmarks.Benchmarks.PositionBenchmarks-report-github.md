```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean       | Error     | StdDev     | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 120.672 ns | 1.3075 ns |  1.8751 ns | 120.413 ns | 17.08 |    0.39 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.068 ns | 0.0834 ns |  0.1223 ns |   7.073 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 613.672 ns | 7.4877 ns | 10.7386 ns | 612.385 ns | 86.85 |    2.10 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 557.886 ns | 7.7340 ns | 11.5760 ns | 551.738 ns | 78.95 |    2.10 | 0.0601 |    1008 B |       42.00 |
