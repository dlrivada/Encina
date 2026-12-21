```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.32 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|---------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 987.15 μs | 339.88 μs | 18.63 μs |  1.00 |    0.00 | 340.63 KB |       1.000 |
| AddAsync                  |  98.06 μs | 514.28 μs | 28.19 μs |  0.10 |    0.02 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 225.89 μs | 424.52 μs | 23.27 μs |  0.23 |    0.02 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 218.41 μs | 494.07 μs | 27.08 μs |  0.22 |    0.02 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 639.64 μs | 297.98 μs | 16.33 μs |  0.65 |    0.02 | 162.39 KB |       0.477 |
