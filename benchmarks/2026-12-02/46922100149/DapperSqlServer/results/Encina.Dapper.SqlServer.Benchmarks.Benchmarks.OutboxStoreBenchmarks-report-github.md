```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.85 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error       | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|------------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  |   913.0 μs |    67.78 μs |  3.72 μs |  1.00 |    0.00 | 0.9766 |  17.79 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,100.1 μs | 1,298.70 μs | 71.19 μs |  1.21 |    0.07 | 3.9063 |  64.06 KB |        3.60 |
