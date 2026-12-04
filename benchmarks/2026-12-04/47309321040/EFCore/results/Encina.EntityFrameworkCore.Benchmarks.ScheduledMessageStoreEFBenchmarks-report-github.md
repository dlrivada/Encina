```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.92GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.5 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|----------:|------------:|
| GetDueMessagesAsync       | 1,352.55 μs | 177.59 μs |  9.734 μs |  1.00 | 346.66 KB |       1.000 |
| AddAsync                  |    62.99 μs | 192.60 μs | 10.557 μs |  0.05 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  |   186.59 μs | 425.02 μs | 23.297 μs |  0.14 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         |   192.43 μs | 248.20 μs | 13.605 μs |  0.14 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync |   784.03 μs | 394.99 μs | 21.651 μs |  0.58 | 165.34 KB |       0.477 |
