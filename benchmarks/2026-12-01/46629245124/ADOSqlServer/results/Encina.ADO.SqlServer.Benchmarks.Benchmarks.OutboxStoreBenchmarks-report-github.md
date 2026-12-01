```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.08GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.02 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  |   874.2 μs |  75.62 μs |  4.15 μs |  1.00 |    0.00 | 0.9766 |  17.66 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,202.2 μs | 345.19 μs | 18.92 μs |  1.38 |    0.02 | 5.8594 | 125.63 KB |        7.11 |
