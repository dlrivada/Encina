```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.12 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,298.31 μs | 201.66 μs | 11.054 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |    65.38 μs |  82.36 μs |  4.515 μs |  0.05 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   216.18 μs | 495.85 μs | 27.179 μs |  0.17 |    0.02 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   203.04 μs | 557.55 μs | 30.561 μs |  0.16 |    0.02 |  12.95 KB |       0.038 |
| GetRecurringMessagesAsync |   758.89 μs | 755.14 μs | 41.392 μs |  0.58 |    0.03 | 162.26 KB |       0.477 |
