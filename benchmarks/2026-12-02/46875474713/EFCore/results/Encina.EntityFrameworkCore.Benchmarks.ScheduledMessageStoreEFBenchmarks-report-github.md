```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.5 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,345.93 μs | 137.31 μs |  7.526 μs |  1.00 |    0.00 | 346.55 KB |       1.000 |
| AddAsync                  |    57.34 μs |  16.84 μs |  0.923 μs |  0.04 |    0.00 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  |   179.37 μs | 223.95 μs | 12.275 μs |  0.13 |    0.01 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         |   191.25 μs | 395.99 μs | 21.706 μs |  0.14 |    0.01 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync |   790.46 μs | 521.68 μs | 28.595 μs |  0.59 |    0.02 | 165.34 KB |       0.477 |
