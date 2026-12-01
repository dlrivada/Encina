```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.53 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error       | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|------------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,445.54 μs | 1,087.01 μs | 59.583 μs |  1.00 |    0.00 | 346.55 KB |       1.000 |
| AddAsync                  |    57.51 μs |    20.99 μs |  1.151 μs |  0.04 |    0.00 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  |   171.72 μs |   167.45 μs |  9.178 μs |  0.12 |    0.01 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         |   176.49 μs |   236.85 μs | 12.983 μs |  0.12 |    0.01 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync |   788.50 μs |    15.72 μs |  0.862 μs |  0.55 |    0.02 | 165.23 KB |       0.477 |
