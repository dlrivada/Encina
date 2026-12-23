```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.923 ns | 0.2409 ns | 0.0132 ns |  0.49 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 3.922 ns | 0.4909 ns | 0.0269 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 5.055 ns | 2.6128 ns | 0.1432 ns |  1.29 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 3.694 ns | 1.3323 ns | 0.0730 ns |  0.94 |    0.02 | 0.0019 |      32 B |        1.33 |
