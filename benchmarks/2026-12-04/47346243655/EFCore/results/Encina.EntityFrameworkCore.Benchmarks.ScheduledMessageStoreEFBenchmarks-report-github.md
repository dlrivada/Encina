```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.45 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,366.69 μs | 312.88 μs | 17.150 μs |  1.00 |    0.00 | 346.86 KB |       1.000 |
| AddAsync                  |    57.73 μs |  28.18 μs |  1.544 μs |  0.04 |    0.00 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  |   173.36 μs | 124.46 μs |  6.822 μs |  0.13 |    0.00 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         |   185.50 μs | 481.76 μs | 26.407 μs |  0.14 |    0.02 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync |   800.40 μs | 754.65 μs | 41.365 μs |  0.59 |    0.03 | 165.49 KB |       0.477 |
