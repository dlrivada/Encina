```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 142.830 ns |  9.7482 ns | 0.5343 ns | 17.37 |    0.08 | 0.0010 |      96 B |        4.00 |
| CreatePosition   |   8.224 ns |  0.5656 ns | 0.0310 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 588.694 ns | 34.5367 ns | 1.8931 ns | 71.58 |    0.31 | 0.0114 |    1024 B |       42.67 |
| ToBytes          | 551.868 ns | 67.3616 ns | 3.6923 ns | 67.11 |    0.45 | 0.0114 |    1008 B |       42.00 |
