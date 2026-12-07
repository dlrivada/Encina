```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.72 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,559.59 μs | 458.06 μs | 25.108 μs |  1.00 |    0.00 | 346.55 KB |       1.000 |
| AddAsync                  |    69.68 μs |  73.37 μs |  4.022 μs |  0.04 |    0.00 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  |   185.03 μs | 206.29 μs | 11.308 μs |  0.12 |    0.01 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         |   191.97 μs | 521.47 μs | 28.584 μs |  0.12 |    0.02 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync |   815.97 μs | 928.07 μs | 50.871 μs |  0.52 |    0.03 | 165.23 KB |       0.477 |
