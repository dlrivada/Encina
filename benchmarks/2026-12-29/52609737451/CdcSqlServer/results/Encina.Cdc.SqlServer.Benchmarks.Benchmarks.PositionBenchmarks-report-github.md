```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.64 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.904 ns | 0.4923 ns | 0.0270 ns |  0.51 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 3.720 ns | 0.2206 ns | 0.0121 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 4.962 ns | 1.6699 ns | 0.0915 ns |  1.33 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 3.540 ns | 1.2239 ns | 0.0671 ns |  0.95 |    0.02 | 0.0019 |      32 B |        1.33 |
