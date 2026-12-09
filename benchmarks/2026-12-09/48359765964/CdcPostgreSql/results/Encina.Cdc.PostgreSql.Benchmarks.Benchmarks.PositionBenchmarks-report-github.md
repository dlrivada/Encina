```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.96 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.526 ns | 0.3556 ns | 0.0195 ns |  0.51 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 4.987 ns | 2.0642 ns | 0.1131 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.365 ns | 1.0265 ns | 0.0563 ns |  1.28 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 7.888 ns | 2.1472 ns | 0.1177 ns |  1.58 |    0.04 | 0.0019 |      32 B |        1.33 |
