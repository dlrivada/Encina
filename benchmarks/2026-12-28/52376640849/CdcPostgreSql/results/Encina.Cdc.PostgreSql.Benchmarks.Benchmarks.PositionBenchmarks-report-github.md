```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.39 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.405 ns | 0.0365 ns | 0.0020 ns |  0.37 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 6.555 ns | 1.0912 ns | 0.0598 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 7.533 ns | 0.9762 ns | 0.0535 ns |  1.15 |    0.01 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 8.195 ns | 1.9707 ns | 0.1080 ns |  1.25 |    0.02 | 0.0004 |      32 B |        1.33 |
