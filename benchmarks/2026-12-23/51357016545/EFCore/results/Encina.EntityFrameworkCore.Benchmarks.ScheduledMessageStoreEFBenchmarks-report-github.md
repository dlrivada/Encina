```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 761.02 μs | 516.90 μs | 28.333 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |  40.82 μs | 153.82 μs |  8.431 μs |  0.05 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 169.49 μs | 693.20 μs | 37.997 μs |  0.22 |    0.04 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 127.97 μs | 267.00 μs | 14.635 μs |  0.17 |    0.02 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 462.91 μs | 763.36 μs | 41.842 μs |  0.61 |    0.05 | 162.16 KB |       0.477 |
