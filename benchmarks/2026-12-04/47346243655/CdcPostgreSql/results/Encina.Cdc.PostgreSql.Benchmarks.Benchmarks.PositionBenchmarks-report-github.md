```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.88 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.951 ns | 0.1786 ns | 0.0098 ns |  0.47 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 6.230 ns | 1.3503 ns | 0.0740 ns |  1.00 |    0.00 | 0.0010 |      24 B |        1.00 |
| FromBytes        | 7.892 ns | 0.8505 ns | 0.0466 ns |  1.27 |    0.01 | 0.0010 |      24 B |        1.00 |
| ToBytes          | 8.159 ns | 1.0128 ns | 0.0555 ns |  1.31 |    0.02 | 0.0013 |      32 B |        1.33 |
