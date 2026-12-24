```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,366.59 μs | 244.03 μs | 13.376 μs |  1.00 |    0.00 | 340.35 KB |       1.000 |
| AddAsync                  |    58.39 μs |  39.64 μs |  2.173 μs |  0.04 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   195.15 μs | 386.07 μs | 21.162 μs |  0.14 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   188.61 μs | 445.95 μs | 24.444 μs |  0.14 |    0.02 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   804.50 μs | 203.22 μs | 11.139 μs |  0.59 |    0.01 | 162.04 KB |       0.476 |
