```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.64 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error       | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|------------:|---------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,108.33 μs |   847.41 μs | 46.45 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |    83.73 μs |   220.33 μs | 12.08 μs |  0.08 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   256.70 μs |   334.67 μs | 18.34 μs |  0.23 |    0.02 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   232.99 μs |   267.70 μs | 14.67 μs |  0.21 |    0.01 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   707.84 μs | 1,036.56 μs | 56.82 μs |  0.64 |    0.05 | 162.15 KB |       0.477 |
