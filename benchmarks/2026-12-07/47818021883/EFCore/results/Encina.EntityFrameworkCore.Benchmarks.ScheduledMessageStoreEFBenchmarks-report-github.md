```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.73 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |-----------:|---------:|---------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,440.6 μs | 458.6 μs | 25.14 μs |  1.00 |    0.00 | 346.77 KB |       1.000 |
| AddAsync                  |   102.7 μs | 379.0 μs | 20.77 μs |  0.07 |    0.01 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  |   232.1 μs | 124.0 μs |  6.80 μs |  0.16 |    0.00 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         |   232.1 μs | 723.8 μs | 39.67 μs |  0.16 |    0.02 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync |   834.8 μs | 720.8 μs | 39.51 μs |  0.58 |    0.03 | 165.23 KB |       0.476 |
