```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.34 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,028.78 μs | 437.82 μs | 23.998 μs |  1.00 |    0.00 | 340.35 KB |       1.000 |
| AddAsync                  |    80.86 μs | 117.43 μs |  6.437 μs |  0.08 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   223.10 μs | 582.40 μs | 31.923 μs |  0.22 |    0.03 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   222.88 μs | 292.12 μs | 16.012 μs |  0.22 |    0.01 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   627.50 μs |  81.81 μs |  4.484 μs |  0.61 |    0.01 | 162.04 KB |       0.476 |
