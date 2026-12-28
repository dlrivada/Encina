```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.67 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|----------:|------------:|
| GetDueMessagesAsync       | 1,373.04 μs | 311.70 μs | 17.085 μs |  1.00 | 340.23 KB |       1.000 |
| AddAsync                  |    60.29 μs | 132.91 μs |  7.285 μs |  0.04 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   183.42 μs | 287.33 μs | 15.749 μs |  0.13 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   203.08 μs | 344.67 μs | 18.893 μs |  0.15 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   749.21 μs | 220.93 μs | 12.110 μs |  0.55 | 162.04 KB |       0.476 |
