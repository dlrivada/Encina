```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,286.98 μs | 295.42 μs | 16.193 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |    85.96 μs | 120.81 μs |  6.622 μs |  0.07 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   248.09 μs | 439.46 μs | 24.088 μs |  0.19 |    0.02 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   237.36 μs | 192.22 μs | 10.536 μs |  0.18 |    0.01 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   753.84 μs | 414.08 μs | 22.697 μs |  0.59 |    0.02 | 162.04 KB |       0.476 |
