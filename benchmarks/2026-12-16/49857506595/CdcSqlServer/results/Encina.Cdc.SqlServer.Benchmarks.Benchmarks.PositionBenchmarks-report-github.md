```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.41 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.411 ns | 0.0664 ns | 0.0036 ns |  0.50 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 4.863 ns | 1.9004 ns | 0.1042 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 5.907 ns | 0.1246 ns | 0.0068 ns |  1.21 |    0.02 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 6.098 ns | 1.3254 ns | 0.0726 ns |  1.25 |    0.03 | 0.0004 |      32 B |        1.33 |
