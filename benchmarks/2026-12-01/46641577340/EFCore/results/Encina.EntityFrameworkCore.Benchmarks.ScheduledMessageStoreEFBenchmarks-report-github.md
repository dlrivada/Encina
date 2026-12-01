```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,368.08 μs | 517.26 μs | 28.353 μs |  1.00 |    0.00 | 346.86 KB |       1.000 |
| AddAsync                  |    94.66 μs |  81.71 μs |  4.479 μs |  0.07 |    0.00 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  |   257.76 μs | 522.13 μs | 28.620 μs |  0.19 |    0.02 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         |   297.81 μs | 561.57 μs | 30.782 μs |  0.22 |    0.02 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync |   859.77 μs | 150.15 μs |  8.230 μs |  0.63 |    0.01 | 165.23 KB |       0.476 |
