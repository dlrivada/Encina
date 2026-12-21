```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.58 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,007.36 μs | 694.22 μs | 38.052 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |    49.38 μs |  78.29 μs |  4.291 μs |  0.05 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   144.26 μs | 296.18 μs | 16.235 μs |  0.14 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   158.89 μs | 270.61 μs | 14.833 μs |  0.16 |    0.01 |  13.13 KB |       0.039 |
| GetRecurringMessagesAsync |   593.43 μs | 581.12 μs | 31.853 μs |  0.59 |    0.03 | 162.04 KB |       0.476 |
