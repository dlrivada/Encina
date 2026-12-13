```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.46 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.871 ns | 0.0109 ns | 0.0160 ns | 2.862 ns |  0.50 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.753 ns | 0.0737 ns | 0.1081 ns | 5.750 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.335 ns | 0.0896 ns | 0.1340 ns | 7.323 ns |  1.28 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.677 ns | 0.1642 ns | 0.2457 ns | 6.624 ns |  1.16 |    0.05 | 0.0019 |      32 B |        1.33 |
