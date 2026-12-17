```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,428.30 μs | 513.19 μs | 28.130 μs |  1.00 |    0.00 | 340.53 KB |       1.000 |
| AddAsync                  |    63.78 μs |  95.08 μs |  5.212 μs |  0.04 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   265.57 μs | 342.52 μs | 18.774 μs |  0.19 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   255.82 μs | 524.79 μs | 28.766 μs |  0.18 |    0.02 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   821.34 μs | 990.50 μs | 54.293 μs |  0.58 |    0.03 | 162.04 KB |       0.476 |
