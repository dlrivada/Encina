```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.403 ns | 0.0038 ns | 0.0058 ns | 2.403 ns |  0.42 |    0.03 |      - |         - |        0.00 |
| CreatePosition   | 5.721 ns | 0.2660 ns | 0.3981 ns | 5.766 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 5.983 ns | 0.1804 ns | 0.2644 ns | 5.868 ns |  1.05 |    0.09 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 5.970 ns | 0.3492 ns | 0.5009 ns | 5.585 ns |  1.05 |    0.11 | 0.0004 |      32 B |        1.33 |
