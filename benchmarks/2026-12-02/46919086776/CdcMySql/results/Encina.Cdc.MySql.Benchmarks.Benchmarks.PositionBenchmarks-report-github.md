```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.83 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.392 ns |   0.6076 ns | 0.0333 ns |   0.62 |    0.02 |      - |         - |        0.00 |
| CreateGtidPosition   |     8.658 ns |   4.7673 ns | 0.2613 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   764.538 ns |  81.6887 ns | 4.4776 ns |  88.36 |    2.39 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,113.136 ns | 171.1662 ns | 9.3822 ns | 128.65 |    3.55 | 0.0286 |     504 B |       12.60 |
