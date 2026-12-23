```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|----------:|------------:|
| GetDueMessagesAsync       | 1,374.29 μs | 638.08 μs | 34.975 μs |  1.00 | 340.23 KB |       1.000 |
| AddAsync                  |    60.64 μs |  47.88 μs |  2.625 μs |  0.04 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   171.04 μs | 157.90 μs |  8.655 μs |  0.12 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   173.10 μs | 175.66 μs |  9.628 μs |  0.13 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   755.78 μs | 195.45 μs | 10.713 μs |  0.55 | 162.04 KB |       0.476 |
