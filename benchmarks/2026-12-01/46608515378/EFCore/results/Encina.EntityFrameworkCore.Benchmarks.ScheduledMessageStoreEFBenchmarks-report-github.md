```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.17 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|----------:|------------:|
| GetDueMessagesAsync       | 1,046.08 μs | 219.26 μs | 12.018 μs |  1.00 | 349.05 KB |       1.000 |
| AddAsync                  |    76.82 μs |  18.24 μs |  1.000 μs |  0.07 |   3.42 KB |       0.010 |
| RescheduleRecurringAsync  |   212.29 μs | 313.13 μs | 17.164 μs |  0.20 |  13.13 KB |       0.038 |
| MarkAsFailedAsync         |   206.76 μs | 175.43 μs |  9.616 μs |  0.20 |  13.03 KB |       0.037 |
| GetRecurringMessagesAsync |   615.52 μs | 145.03 μs |  7.950 μs |  0.59 | 166.55 KB |       0.477 |
