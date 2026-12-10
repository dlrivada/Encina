```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 984.24 μs | 109.98 μs |  6.028 μs |  1.00 |    0.00 | 340.34 KB |       1.000 |
| AddAsync                  |  83.01 μs | 152.40 μs |  8.354 μs |  0.08 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 210.68 μs | 216.17 μs | 11.849 μs |  0.21 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 202.22 μs |  88.36 μs |  4.843 μs |  0.21 |    0.00 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 626.86 μs | 361.31 μs | 19.805 μs |  0.64 |    0.02 | 162.04 KB |       0.476 |
