```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.492 ns | 0.0333 ns | 0.0018 ns |  0.47 |    0.02 |      - |         - |        0.00 |
| CreatePosition   | 5.366 ns | 4.2009 ns | 0.2303 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.625 ns | 2.3055 ns | 0.1264 ns |  1.24 |    0.05 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.527 ns | 1.1241 ns | 0.0616 ns |  1.03 |    0.04 | 0.0019 |      32 B |        1.33 |
