```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.5 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 982.67 μs | 340.81 μs | 18.681 μs |  1.00 |    0.00 | 346.55 KB |       1.000 |
| AddAsync                  |  57.06 μs | 175.67 μs |  9.629 μs |  0.06 |    0.01 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  | 281.20 μs | 885.64 μs | 48.545 μs |  0.29 |    0.04 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         | 183.95 μs | 492.99 μs | 27.023 μs |  0.19 |    0.02 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync | 599.47 μs | 398.64 μs | 21.851 μs |  0.61 |    0.02 | 165.23 KB |       0.477 |
