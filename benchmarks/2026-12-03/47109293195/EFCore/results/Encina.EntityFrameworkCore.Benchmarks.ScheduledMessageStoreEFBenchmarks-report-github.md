```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.41 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|----------:|------------:|
| GetDueMessagesAsync       | 1,398.62 μs | 184.63 μs | 10.120 μs |  1.00 | 346.55 KB |       1.000 |
| AddAsync                  |    59.19 μs |  68.01 μs |  3.728 μs |  0.04 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  |   193.51 μs | 285.17 μs | 15.631 μs |  0.14 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         |   178.29 μs | 158.13 μs |  8.668 μs |  0.13 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync |   740.08 μs | 144.11 μs |  7.899 μs |  0.53 | 165.23 KB |       0.477 |
