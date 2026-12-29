```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.65 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|----------:|------------:|
| GetDueMessagesAsync       | 1,377.17 μs | 230.50 μs | 12.635 μs |  1.00 | 340.23 KB |       1.000 |
| AddAsync                  |    61.56 μs | 141.20 μs |  7.740 μs |  0.04 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   171.06 μs | 155.83 μs |  8.542 μs |  0.12 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   178.13 μs | 349.45 μs | 19.154 μs |  0.13 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   748.15 μs | 262.51 μs | 14.389 μs |  0.54 | 162.27 KB |       0.477 |
