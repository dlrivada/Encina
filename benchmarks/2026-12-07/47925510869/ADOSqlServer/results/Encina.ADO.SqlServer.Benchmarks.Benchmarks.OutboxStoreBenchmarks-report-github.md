```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.28 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 992.0 μs | 1,972.39 μs | 108.11 μs |  1.00 |    0.00 |      - |  17.66 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 899.3 μs |    45.54 μs |   2.50 μs |  0.91 |    0.08 | 6.8359 | 125.64 KB |        7.11 |
