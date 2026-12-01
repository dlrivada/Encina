```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.47 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,290.72 μs |  63.23 μs |  3.466 μs |  1.00 |    0.00 | 346.66 KB |       1.000 |
| AddAsync                  |    76.52 μs | 121.06 μs |  6.636 μs |  0.06 |    0.00 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  |   193.13 μs | 341.01 μs | 18.692 μs |  0.15 |    0.01 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         |   225.19 μs | 457.90 μs | 25.099 μs |  0.17 |    0.02 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync |   740.86 μs | 381.12 μs | 20.890 μs |  0.57 |    0.01 | 165.23 KB |       0.477 |
