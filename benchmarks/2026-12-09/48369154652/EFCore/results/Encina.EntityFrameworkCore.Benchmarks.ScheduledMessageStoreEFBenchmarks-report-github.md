```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.12 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,419.97 μs | 467.86 μs | 25.645 μs |  1.00 |    0.00 | 340.34 KB |       1.000 |
| AddAsync                  |    66.27 μs | 140.07 μs |  7.678 μs |  0.05 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   211.55 μs | 262.08 μs | 14.365 μs |  0.15 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   248.68 μs | 413.20 μs | 22.649 μs |  0.18 |    0.01 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   780.15 μs | 585.21 μs | 32.077 μs |  0.55 |    0.02 | 162.04 KB |       0.476 |
