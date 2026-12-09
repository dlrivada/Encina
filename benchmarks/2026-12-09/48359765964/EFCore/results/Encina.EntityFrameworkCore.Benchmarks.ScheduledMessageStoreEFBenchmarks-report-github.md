```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|---------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,284.45 μs | 973.64 μs | 53.37 μs |  1.00 |    0.00 | 340.35 KB |       1.000 |
| AddAsync                  |    78.88 μs | 199.16 μs | 10.92 μs |  0.06 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   206.44 μs | 385.18 μs | 21.11 μs |  0.16 |    0.02 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   209.83 μs | 359.57 μs | 19.71 μs |  0.16 |    0.01 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   768.56 μs | 635.50 μs | 34.83 μs |  0.60 |    0.03 | 162.04 KB |       0.476 |
