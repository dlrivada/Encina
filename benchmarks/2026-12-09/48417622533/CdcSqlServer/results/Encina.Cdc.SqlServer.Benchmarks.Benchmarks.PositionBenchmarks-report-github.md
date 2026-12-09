```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.500 ns | 0.2241 ns | 0.0123 ns |  0.49 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 5.090 ns | 0.9194 ns | 0.0504 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.540 ns | 1.5754 ns | 0.0864 ns |  1.28 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.441 ns | 2.9929 ns | 0.1641 ns |  1.07 |    0.03 | 0.0019 |      32 B |        1.33 |
