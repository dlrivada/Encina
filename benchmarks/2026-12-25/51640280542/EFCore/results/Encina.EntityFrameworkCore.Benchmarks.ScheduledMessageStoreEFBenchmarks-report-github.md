```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.48GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.26 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|----------:|------------:|
| GetDueMessagesAsync       | 1,091.13 μs | 440.58 μs | 24.150 μs |  1.00 | 340.23 KB |       1.000 |
| AddAsync                  |    74.58 μs |  23.78 μs |  1.303 μs |  0.07 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   196.33 μs | 138.79 μs |  7.608 μs |  0.18 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   198.10 μs | 110.26 μs |  6.044 μs |  0.18 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   658.32 μs | 127.05 μs |  6.964 μs |  0.60 | 162.04 KB |       0.476 |
