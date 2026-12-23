```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.07 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.499 ns | 0.0966 ns | 0.0053 ns |  0.45 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.516 ns | 1.6343 ns | 0.0896 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.643 ns | 1.8879 ns | 0.1035 ns |  1.20 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.494 ns | 3.2765 ns | 0.1796 ns |  1.18 |    0.03 | 0.0019 |      32 B |        1.33 |
