```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.66 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,390.62 μs |  90.75 μs |  4.974 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |    59.53 μs |  38.47 μs |  2.109 μs |  0.04 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   169.99 μs | 127.41 μs |  6.984 μs |  0.12 |    0.00 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   198.93 μs | 365.27 μs | 20.022 μs |  0.14 |    0.01 |  12.95 KB |       0.038 |
| GetRecurringMessagesAsync |   771.97 μs | 557.11 μs | 30.537 μs |  0.56 |    0.02 | 162.35 KB |       0.477 |
