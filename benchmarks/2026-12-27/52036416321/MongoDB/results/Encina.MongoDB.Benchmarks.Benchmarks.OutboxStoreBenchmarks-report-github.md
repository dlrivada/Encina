```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.47 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean     | Error   | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|--------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 422.3 μs | 2.74 μs |  3.92 μs |  1.00 |    0.00 | 0.9766 |  20.69 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 915.7 μs | 9.20 μs | 13.48 μs |  2.17 |    0.04 | 4.8828 |  93.56 KB |        4.52 |
