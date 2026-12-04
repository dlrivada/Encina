```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.84GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.89 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  |   903.4 μs |  83.74 μs |  4.59 μs |  1.00 |    0.00 | 0.9766 |  17.79 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,036.8 μs | 301.09 μs | 16.50 μs |  1.15 |    0.02 | 3.9063 |  64.06 KB |        3.60 |
