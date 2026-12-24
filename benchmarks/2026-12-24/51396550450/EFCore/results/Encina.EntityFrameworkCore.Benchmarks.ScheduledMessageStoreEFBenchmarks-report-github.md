```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.63 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,266.78 μs |  92.24 μs |  5.056 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |    80.66 μs | 141.86 μs |  7.776 μs |  0.06 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   207.11 μs |  98.92 μs |  5.422 μs |  0.16 |    0.00 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   209.29 μs | 283.33 μs | 15.530 μs |  0.17 |    0.01 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   695.54 μs | 574.47 μs | 31.489 μs |  0.55 |    0.02 | 162.04 KB |       0.476 |
