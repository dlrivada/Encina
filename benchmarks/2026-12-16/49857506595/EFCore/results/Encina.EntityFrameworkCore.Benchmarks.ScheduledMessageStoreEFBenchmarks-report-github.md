```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|----------:|------------:|
| GetDueMessagesAsync       | 1,425.53 μs | 210.88 μs | 11.559 μs |  1.00 | 340.23 KB |       1.000 |
| AddAsync                  |    58.09 μs |  64.38 μs |  3.529 μs |  0.04 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   180.03 μs | 294.40 μs | 16.137 μs |  0.13 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   169.71 μs | 105.79 μs |  5.799 μs |  0.12 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   793.34 μs | 416.54 μs | 22.832 μs |  0.56 | 162.19 KB |       0.477 |
