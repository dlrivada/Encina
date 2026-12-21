```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error       | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|------------:|---------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 827.08 μs | 1,621.98 μs | 88.91 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |  45.84 μs |   291.51 μs | 15.98 μs |  0.06 |    0.02 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 137.94 μs |   635.70 μs | 34.85 μs |  0.17 |    0.04 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 262.69 μs |   784.69 μs | 43.01 μs |  0.32 |    0.05 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 533.45 μs | 1,262.26 μs | 69.19 μs |  0.65 |    0.09 | 162.04 KB |       0.476 |
