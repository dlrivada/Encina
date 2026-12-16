```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.04GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.64 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 141.218 ns |   5.292 ns |  0.2901 ns | 17.15 |    0.20 | 0.0010 |      96 B |        4.00 |
| CreatePosition   |   8.234 ns |   2.005 ns |  0.1099 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 586.401 ns | 380.937 ns | 20.8804 ns | 71.23 |    2.34 | 0.0114 |    1024 B |       42.67 |
| ToBytes          | 543.182 ns |  30.513 ns |  1.6725 ns | 65.98 |    0.78 | 0.0114 |    1008 B |       42.00 |
