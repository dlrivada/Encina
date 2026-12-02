```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error       | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|------------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,000.48 μs |   271.94 μs | 14.906 μs |  1.00 |    0.00 | 346.66 KB |       1.000 |
| AddAsync                  |    50.20 μs |    37.12 μs |  2.035 μs |  0.05 |    0.00 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  |   142.24 μs |   169.28 μs |  9.279 μs |  0.14 |    0.01 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         |   202.39 μs | 1,386.21 μs | 75.983 μs |  0.20 |    0.07 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync |   570.65 μs |   406.34 μs | 22.273 μs |  0.57 |    0.02 | 165.34 KB |       0.477 |
