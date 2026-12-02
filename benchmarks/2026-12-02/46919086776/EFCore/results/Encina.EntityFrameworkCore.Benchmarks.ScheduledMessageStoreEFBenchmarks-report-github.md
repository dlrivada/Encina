```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.46 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 761.35 μs | 303.31 μs | 16.625 μs |  1.00 |    0.00 | 346.86 KB |       1.000 |
| AddAsync                  |  36.83 μs | 135.91 μs |  7.450 μs |  0.05 |    0.01 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  | 123.21 μs | 414.30 μs | 22.709 μs |  0.16 |    0.03 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         | 124.98 μs | 303.38 μs | 16.629 μs |  0.16 |    0.02 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync | 440.01 μs | 445.89 μs | 24.441 μs |  0.58 |    0.03 | 165.23 KB |       0.476 |
