```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.93GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.5 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,431.45 μs | 372.12 μs | 20.397 μs |  1.00 |    0.00 | 346.63 KB |       1.000 |
| AddAsync                  |    80.68 μs | 101.77 μs |  5.578 μs |  0.06 |    0.00 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  |   216.14 μs | 456.38 μs | 25.016 μs |  0.15 |    0.02 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         |   234.00 μs | 502.96 μs | 27.569 μs |  0.16 |    0.02 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync |   863.68 μs | 225.21 μs | 12.345 μs |  0.60 |    0.01 | 165.23 KB |       0.477 |
