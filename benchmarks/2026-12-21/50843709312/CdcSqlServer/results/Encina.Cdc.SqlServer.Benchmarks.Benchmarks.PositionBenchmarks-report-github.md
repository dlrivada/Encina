```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.02 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.786 ns | 0.2581 ns | 0.0141 ns |  0.44 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 6.386 ns | 0.9943 ns | 0.0545 ns |  1.00 |    0.00 | 0.0010 |      24 B |        1.00 |
| FromBytes        | 8.204 ns | 1.5839 ns | 0.0868 ns |  1.28 |    0.02 | 0.0010 |      24 B |        1.00 |
| ToBytes          | 8.154 ns | 0.5975 ns | 0.0328 ns |  1.28 |    0.01 | 0.0013 |      32 B |        1.33 |
