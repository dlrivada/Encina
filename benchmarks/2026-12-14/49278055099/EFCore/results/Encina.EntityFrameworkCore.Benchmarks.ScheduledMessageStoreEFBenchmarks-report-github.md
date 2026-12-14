```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error        | StdDev     | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|-------------:|-----------:|------------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,340.56 μs | 1,441.873 μs |  79.034 μs | 1,311.90 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |    80.61 μs |     9.306 μs |   0.510 μs |    80.85 μs |  0.06 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   234.10 μs |    95.187 μs |   5.218 μs |   237.10 μs |  0.18 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   208.13 μs |   376.142 μs |  20.618 μs |   196.36 μs |  0.16 |    0.02 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   947.93 μs | 7,166.125 μs | 392.799 μs |   732.34 μs |  0.71 |    0.26 | 162.15 KB |       0.477 |
