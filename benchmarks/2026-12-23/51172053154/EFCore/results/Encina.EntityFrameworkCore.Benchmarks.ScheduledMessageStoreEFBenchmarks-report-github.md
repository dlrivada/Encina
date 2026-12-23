```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.84GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.6 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error       | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|------------:|---------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 950.52 μs | 1,153.51 μs | 63.23 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |  57.13 μs |   275.84 μs | 15.12 μs |  0.06 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 243.45 μs |   880.87 μs | 48.28 μs |  0.26 |    0.05 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 206.69 μs |   673.24 μs | 36.90 μs |  0.22 |    0.04 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 666.19 μs | 1,079.97 μs | 59.20 μs |  0.70 |    0.07 | 162.04 KB |       0.476 |
