```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.28 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.404 ns | 0.0762 ns | 0.0042 ns |  0.43 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 5.542 ns | 0.9355 ns | 0.0513 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 7.072 ns | 2.6895 ns | 0.1474 ns |  1.28 |    0.03 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 5.944 ns | 0.7957 ns | 0.0436 ns |  1.07 |    0.01 | 0.0004 |      32 B |        1.33 |
