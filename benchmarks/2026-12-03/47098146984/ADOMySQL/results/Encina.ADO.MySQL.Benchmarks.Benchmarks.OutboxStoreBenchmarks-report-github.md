```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.28 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error      | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|-----------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 636.7 μs | 1,070.3 μs | 58.67 μs |  1.00 |    0.00 |      - |   6.96 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 311.4 μs |   287.2 μs | 15.74 μs |  0.49 |    0.04 | 2.9297 |  48.63 KB |        6.99 |
