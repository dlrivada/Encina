```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.52 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,083.15 μs | 145.38 μs |  7.969 μs |  1.00 |    0.00 | 349.05 KB |       1.000 |
| AddAsync                  |    50.11 μs |  58.49 μs |  3.206 μs |  0.05 |    0.00 |   3.42 KB |       0.010 |
| RescheduleRecurringAsync  |   147.83 μs | 357.72 μs | 19.608 μs |  0.14 |    0.02 |  13.13 KB |       0.038 |
| MarkAsFailedAsync         |   145.08 μs | 125.20 μs |  6.863 μs |  0.13 |    0.01 |  13.03 KB |       0.037 |
| GetRecurringMessagesAsync |   603.78 μs | 191.20 μs | 10.480 μs |  0.56 |    0.01 | 166.55 KB |       0.477 |
