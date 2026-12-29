```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.6 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|----------:|------------:|
| GetDueMessagesAsync       | 1,313.00 μs | 311.53 μs | 17.076 μs |  1.00 | 340.34 KB |       1.000 |
| AddAsync                  |    78.50 μs |  48.84 μs |  2.677 μs |  0.06 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   214.39 μs | 186.16 μs | 10.204 μs |  0.16 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   226.22 μs | 169.72 μs |  9.303 μs |  0.17 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   719.12 μs | 365.83 μs | 20.052 μs |  0.55 | 162.04 KB |       0.476 |
