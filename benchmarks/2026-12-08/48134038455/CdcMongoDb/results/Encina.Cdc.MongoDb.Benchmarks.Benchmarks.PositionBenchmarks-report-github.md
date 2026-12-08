```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 120.067 ns |  15.708 ns | 0.8610 ns | 16.08 |    0.18 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.468 ns |   1.449 ns | 0.0794 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 626.969 ns | 163.753 ns | 8.9759 ns | 83.96 |    1.30 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 568.867 ns | 141.863 ns | 7.7760 ns | 76.18 |    1.14 | 0.0601 |    1008 B |       42.00 |
