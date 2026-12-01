```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.45 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,370.79 μs | 468.10 μs | 25.658 μs |  1.00 |    0.00 | 346.55 KB |       1.000 |
| AddAsync                  |    56.82 μs |  23.47 μs |  1.287 μs |  0.04 |    0.00 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  |   175.74 μs | 204.64 μs | 11.217 μs |  0.13 |    0.01 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         |   172.79 μs | 115.96 μs |  6.356 μs |  0.13 |    0.00 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync |   789.83 μs | 365.72 μs | 20.046 μs |  0.58 |    0.02 |  165.3 KB |       0.477 |
