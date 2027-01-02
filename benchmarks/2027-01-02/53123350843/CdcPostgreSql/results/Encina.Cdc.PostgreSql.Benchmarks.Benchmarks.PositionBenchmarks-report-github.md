```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.489 ns | 0.0116 ns | 0.0006 ns |  0.50 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 4.995 ns | 0.5911 ns | 0.0324 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.605 ns | 2.7329 ns | 0.1498 ns |  1.32 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.537 ns | 0.7428 ns | 0.0407 ns |  1.31 |    0.01 | 0.0019 |      32 B |        1.33 |
