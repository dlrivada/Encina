```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.39GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.66 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.900 ns | 0.0200 ns | 0.0299 ns |  0.48 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 3.990 ns | 0.0472 ns | 0.0692 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 5.098 ns | 0.1125 ns | 0.1683 ns |  1.28 |    0.05 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 3.820 ns | 0.0350 ns | 0.0513 ns |  0.96 |    0.02 | 0.0019 |      32 B |        1.33 |
