```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.83 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.493 ns | 0.0716 ns | 0.0039 ns |  0.43 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 5.792 ns | 0.1320 ns | 0.0072 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.379 ns | 0.2424 ns | 0.0133 ns |  1.10 |    0.00 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.241 ns | 2.5130 ns | 0.1377 ns |  0.90 |    0.02 | 0.0019 |      32 B |        1.33 |
