```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.03 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,387.57 μs | 647.65 μs | 35.500 μs |  1.00 |    0.00 |  340.5 KB |       1.000 |
| AddAsync                  |    88.23 μs |  96.54 μs |  5.292 μs |  0.06 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   284.49 μs | 447.86 μs | 24.549 μs |  0.21 |    0.02 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   284.61 μs | 398.77 μs | 21.858 μs |  0.21 |    0.01 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   849.20 μs | 915.94 μs | 50.206 μs |  0.61 |    0.03 | 162.27 KB |       0.477 |
