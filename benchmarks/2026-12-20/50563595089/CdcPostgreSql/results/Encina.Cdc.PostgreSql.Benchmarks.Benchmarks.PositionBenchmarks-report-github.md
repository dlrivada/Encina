```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 3.039 ns | 0.0112 ns | 0.0157 ns | 3.032 ns |  0.39 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 7.708 ns | 0.0801 ns | 0.1174 ns | 7.740 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 8.280 ns | 0.2934 ns | 0.4392 ns | 8.287 ns |  1.07 |    0.06 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 8.907 ns | 0.4469 ns | 0.6550 ns | 8.377 ns |  1.16 |    0.09 | 0.0004 |      32 B |        1.33 |
