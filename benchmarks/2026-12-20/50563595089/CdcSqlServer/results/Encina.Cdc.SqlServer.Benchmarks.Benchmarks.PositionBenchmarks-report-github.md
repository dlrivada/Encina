```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 3.111 ns | 0.0068 ns | 0.0102 ns | 3.113 ns |  0.43 |    0.02 |      - |         - |        0.00 |
| CreatePosition   | 7.332 ns | 0.2462 ns | 0.3609 ns | 7.559 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 8.056 ns | 0.0674 ns | 0.0967 ns | 8.038 ns |  1.10 |    0.05 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 8.138 ns | 0.3581 ns | 0.5360 ns | 8.164 ns |  1.11 |    0.09 | 0.0004 |      32 B |        1.33 |
