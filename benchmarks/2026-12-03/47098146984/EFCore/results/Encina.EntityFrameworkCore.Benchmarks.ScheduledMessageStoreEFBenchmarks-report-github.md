```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.83GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.16 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|----------:|------------:|
| GetDueMessagesAsync       | 954.32 μs | 239.25 μs | 13.114 μs |  1.00 | 346.55 KB |       1.000 |
| AddAsync                  |  84.53 μs | 287.50 μs | 15.759 μs |  0.09 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  | 202.39 μs |  71.89 μs |  3.940 μs |  0.21 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         | 203.76 μs | 226.20 μs | 12.399 μs |  0.21 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync | 644.81 μs |  84.48 μs |  4.631 μs |  0.68 | 165.23 KB |       0.477 |
