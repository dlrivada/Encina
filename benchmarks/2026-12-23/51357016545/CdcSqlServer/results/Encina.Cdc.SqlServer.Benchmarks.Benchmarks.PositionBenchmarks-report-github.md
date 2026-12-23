```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.749 ns | 0.2223 ns | 0.0122 ns |  0.42 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 6.613 ns | 0.9055 ns | 0.0496 ns |  1.00 |    0.00 | 0.0010 |      24 B |        1.00 |
| FromBytes        | 8.417 ns | 1.6342 ns | 0.0896 ns |  1.27 |    0.01 | 0.0010 |      24 B |        1.00 |
| ToBytes          | 7.621 ns | 4.9177 ns | 0.2696 ns |  1.15 |    0.04 | 0.0013 |      32 B |        1.33 |
