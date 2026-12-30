```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 129.412 ns |  10.3637 ns |  0.5681 ns | 22.15 |    0.16 | 0.0010 |      96 B |        4.00 |
| CreatePosition   |   5.843 ns |   0.7800 ns |  0.0428 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 514.928 ns | 199.5968 ns | 10.9406 ns | 88.13 |    1.71 | 0.0114 |    1024 B |       42.67 |
| ToBytes          | 478.268 ns |  30.9488 ns |  1.6964 ns | 81.85 |    0.58 | 0.0119 |    1008 B |       42.00 |
