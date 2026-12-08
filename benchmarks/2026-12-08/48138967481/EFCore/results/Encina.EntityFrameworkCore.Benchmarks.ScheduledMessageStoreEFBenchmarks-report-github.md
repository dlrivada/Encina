```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.12 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|----------:|------------:|
| GetDueMessagesAsync       | 977.92 μs | 260.31 μs | 14.268 μs |  1.00 | 346.66 KB |       1.000 |
| AddAsync                  |  47.08 μs |  36.43 μs |  1.997 μs |  0.05 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  | 148.34 μs | 233.66 μs | 12.808 μs |  0.15 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         | 138.06 μs | 157.67 μs |  8.642 μs |  0.14 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync | 556.81 μs | 240.43 μs | 13.179 μs |  0.57 | 165.23 KB |       0.477 |
