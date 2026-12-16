```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.37 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,375.46 μs | 346.25 μs | 18.979 μs |  1.00 |    0.00 | 340.47 KB |       1.000 |
| AddAsync                  |    61.61 μs |  41.92 μs |  2.298 μs |  0.04 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   201.11 μs | 275.42 μs | 15.097 μs |  0.15 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   199.72 μs | 336.60 μs | 18.450 μs |  0.15 |    0.01 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   789.96 μs | 412.55 μs | 22.613 μs |  0.57 |    0.02 | 162.04 KB |       0.476 |
