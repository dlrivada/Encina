```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.2 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 2.423 ns | 0.0429 ns | 0.0023 ns |  0.40 |      - |         - |        0.00 |
| CreatePosition   | 6.076 ns | 0.3027 ns | 0.0166 ns |  1.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 6.868 ns | 0.3166 ns | 0.0174 ns |  1.13 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 7.713 ns | 0.6033 ns | 0.0331 ns |  1.27 | 0.0004 |      32 B |        1.33 |
