```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.41 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.874 ns | 0.2018 ns | 0.0111 ns |  0.50 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.721 ns | 1.3384 ns | 0.0734 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.316 ns | 1.2244 ns | 0.0671 ns |  1.28 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 7.610 ns | 0.8160 ns | 0.0447 ns |  1.33 |    0.02 | 0.0019 |      32 B |        1.33 |
