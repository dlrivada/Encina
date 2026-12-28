```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.25 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 765.20 μs | 454.59 μs | 24.917 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |  33.02 μs | 142.08 μs |  7.788 μs |  0.04 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 125.52 μs | 510.17 μs | 27.964 μs |  0.16 |    0.03 |  13.25 KB |       0.039 |
| MarkAsFailedAsync         | 114.55 μs | 470.44 μs | 25.787 μs |  0.15 |    0.03 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 449.42 μs | 633.87 μs | 34.745 μs |  0.59 |    0.04 | 162.35 KB |       0.477 |
