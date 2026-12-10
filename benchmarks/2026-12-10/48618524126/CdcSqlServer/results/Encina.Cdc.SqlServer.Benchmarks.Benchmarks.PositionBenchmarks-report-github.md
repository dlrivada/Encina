```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.834 ns | 0.1195 ns | 0.0065 ns |  0.46 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 4.013 ns | 1.1515 ns | 0.0631 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 4.716 ns | 1.2054 ns | 0.0661 ns |  1.18 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 3.543 ns | 0.2856 ns | 0.0157 ns |  0.88 |    0.01 | 0.0019 |      32 B |        1.33 |
