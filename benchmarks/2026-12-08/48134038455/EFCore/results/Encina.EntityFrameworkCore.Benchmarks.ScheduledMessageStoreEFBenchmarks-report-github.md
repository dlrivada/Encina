```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.73 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error       | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|------------:|---------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 815.31 μs | 1,014.61 μs | 55.61 μs |  1.00 |    0.00 | 346.84 KB |       1.000 |
| AddAsync                  |  56.50 μs |   354.62 μs | 19.44 μs |  0.07 |    0.02 |    3.4 KB |       0.010 |
| RescheduleRecurringAsync  | 151.87 μs | 1,144.98 μs | 62.76 μs |  0.19 |    0.07 |  13.06 KB |       0.038 |
| MarkAsFailedAsync         | 150.53 μs |   842.67 μs | 46.19 μs |  0.19 |    0.05 |  12.96 KB |       0.037 |
| GetRecurringMessagesAsync | 477.38 μs |   790.95 μs | 43.35 μs |  0.59 |    0.06 | 165.23 KB |       0.476 |
