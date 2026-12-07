```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.29GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error      | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|-----------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 579.3 μs | 1,079.0 μs | 59.14 μs |  1.00 |    0.00 |      - |   6.93 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 320.4 μs |   243.6 μs | 13.35 μs |  0.56 |    0.05 | 2.9297 |  48.64 KB |        7.02 |
