```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.46GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |-----------:|---------:|---------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,465.8 μs | 386.7 μs | 21.20 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |   102.4 μs | 130.4 μs |  7.15 μs |  0.07 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   252.4 μs | 384.0 μs | 21.05 μs |  0.17 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   280.4 μs | 585.1 μs | 32.07 μs |  0.19 |    0.02 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   888.4 μs | 644.7 μs | 35.34 μs |  0.61 |    0.02 | 162.39 KB |       0.477 |
