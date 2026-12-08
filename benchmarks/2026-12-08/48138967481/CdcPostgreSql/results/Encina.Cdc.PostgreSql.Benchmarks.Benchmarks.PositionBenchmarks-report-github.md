```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.31GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.842 ns | 0.3035 ns | 0.0166 ns |  0.49 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 3.747 ns | 2.0322 ns | 0.1114 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 4.547 ns | 1.4157 ns | 0.0776 ns |  1.21 |    0.04 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 4.572 ns | 2.2631 ns | 0.1240 ns |  1.22 |    0.04 | 0.0019 |      32 B |        1.33 |
