```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.65 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error       | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|------------:|---------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 846.33 μs | 1,306.70 μs | 71.62 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |  39.86 μs |   234.75 μs | 12.87 μs |  0.05 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 147.30 μs |   611.34 μs | 33.51 μs |  0.17 |    0.04 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 114.95 μs |   362.72 μs | 19.88 μs |  0.14 |    0.02 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 451.73 μs |   577.80 μs | 31.67 μs |  0.54 |    0.05 | 162.04 KB |       0.476 |
