```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.656 ns |   0.0097 ns | 0.0005 ns |   0.72 |    0.03 |      - |         - |        0.00 |
| CreateGtidPosition   |     7.910 ns |   6.3783 ns | 0.3496 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   807.759 ns |  68.8858 ns | 3.7759 ns | 102.25 |    3.95 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,047.467 ns | 129.9630 ns | 7.1237 ns | 132.60 |    5.16 | 0.0286 |     504 B |       12.60 |
