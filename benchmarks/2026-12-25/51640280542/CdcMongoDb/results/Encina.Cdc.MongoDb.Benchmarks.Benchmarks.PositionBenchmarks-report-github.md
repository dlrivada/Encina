```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 120.758 ns |   5.368 ns |  0.2943 ns | 16.16 |    0.58 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.481 ns |   5.770 ns |  0.3163 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 646.432 ns |   9.561 ns |  0.5240 ns | 86.51 |    3.11 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 563.217 ns | 245.039 ns | 13.4314 ns | 75.37 |    3.13 | 0.0601 |    1008 B |       42.00 |
