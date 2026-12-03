```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.46 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error       | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|------------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 943.82 μs | 1,096.15 μs |  60.08 μs |  1.00 |    0.00 | 346.84 KB |       1.000 |
| AddAsync                  |  75.65 μs |   237.57 μs |  13.02 μs |  0.08 |    0.01 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  | 273.90 μs | 1,311.84 μs |  71.91 μs |  0.29 |    0.07 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         | 228.13 μs |   953.68 μs |  52.27 μs |  0.24 |    0.05 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync | 628.91 μs | 2,548.37 μs | 139.68 μs |  0.67 |    0.13 | 165.34 KB |       0.477 |
