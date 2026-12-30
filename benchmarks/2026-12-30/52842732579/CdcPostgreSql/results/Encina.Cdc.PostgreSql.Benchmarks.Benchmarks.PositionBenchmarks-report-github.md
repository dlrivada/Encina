```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.71 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.864 ns | 0.0686 ns | 0.0038 ns |  0.46 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 6.181 ns | 1.3057 ns | 0.0716 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.795 ns | 0.9417 ns | 0.0516 ns |  1.26 |    0.01 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 8.268 ns | 2.2947 ns | 0.1258 ns |  1.34 |    0.02 | 0.0019 |      32 B |        1.33 |
