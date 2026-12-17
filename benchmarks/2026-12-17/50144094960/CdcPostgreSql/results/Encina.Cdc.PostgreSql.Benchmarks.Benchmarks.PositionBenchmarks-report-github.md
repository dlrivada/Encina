```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.77 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.872 ns | 0.3940 ns | 0.0216 ns |  0.50 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.787 ns | 2.2062 ns | 0.1209 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.804 ns | 8.2395 ns | 0.4516 ns |  1.35 |    0.07 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 7.785 ns | 0.7048 ns | 0.0386 ns |  1.35 |    0.02 | 0.0019 |      32 B |        1.33 |
