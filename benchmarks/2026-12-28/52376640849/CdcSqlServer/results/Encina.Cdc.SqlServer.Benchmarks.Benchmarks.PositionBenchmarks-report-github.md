```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.76GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.739 ns | 0.2071 ns | 0.0114 ns |  0.42 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 6.456 ns | 0.5399 ns | 0.0296 ns |  1.00 |    0.00 | 0.0010 |      24 B |        1.00 |
| FromBytes        | 8.293 ns | 0.9380 ns | 0.0514 ns |  1.28 |    0.01 | 0.0010 |      24 B |        1.00 |
| ToBytes          | 7.050 ns | 5.8205 ns | 0.3190 ns |  1.09 |    0.04 | 0.0013 |      32 B |        1.33 |
