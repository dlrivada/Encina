```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.66 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,017.81 μs | 397.72 μs | 21.800 μs |  1.00 |    0.00 | 346.86 KB |       1.000 |
| AddAsync                  |    47.81 μs |  35.16 μs |  1.927 μs |  0.05 |    0.00 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  |   254.59 μs | 736.77 μs | 40.385 μs |  0.25 |    0.03 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         |   141.33 μs | 113.32 μs |  6.212 μs |  0.14 |    0.01 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync |   561.04 μs | 305.17 μs | 16.728 μs |  0.55 |    0.02 | 165.23 KB |       0.476 |
