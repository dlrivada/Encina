```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.499 ns | 0.1141 ns | 0.0063 ns |  0.51 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 4.897 ns | 0.0763 ns | 0.0042 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.440 ns | 2.8531 ns | 0.1564 ns |  1.31 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.363 ns | 1.2133 ns | 0.0665 ns |  1.30 |    0.01 | 0.0019 |      32 B |        1.33 |
