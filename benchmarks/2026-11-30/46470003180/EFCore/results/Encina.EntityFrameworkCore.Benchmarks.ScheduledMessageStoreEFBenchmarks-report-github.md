```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 767.94 μs | 134.67 μs |  7.382 μs |  1.00 |    0.00 | 349.05 KB |       1.000 |
| AddAsync                  |  34.91 μs |  80.05 μs |  4.388 μs |  0.05 |    0.00 |   3.42 KB |       0.010 |
| RescheduleRecurringAsync  | 112.04 μs | 243.68 μs | 13.357 μs |  0.15 |    0.02 |  13.13 KB |       0.038 |
| MarkAsFailedAsync         | 108.04 μs | 272.46 μs | 14.934 μs |  0.14 |    0.02 |  13.03 KB |       0.037 |
| GetRecurringMessagesAsync | 437.08 μs | 288.50 μs | 15.814 μs |  0.57 |    0.02 | 166.55 KB |       0.477 |
