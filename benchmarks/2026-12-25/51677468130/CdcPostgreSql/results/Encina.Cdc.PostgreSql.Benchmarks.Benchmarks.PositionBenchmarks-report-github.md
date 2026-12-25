```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.1 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.874 ns | 0.0111 ns | 0.0159 ns |  0.48 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.932 ns | 0.1040 ns | 0.1557 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.515 ns | 0.1138 ns | 0.1668 ns |  1.27 |    0.04 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 7.720 ns | 0.1401 ns | 0.1963 ns |  1.30 |    0.05 | 0.0019 |      32 B |        1.33 |
