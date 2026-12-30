```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.2 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 795.32 μs | 440.03 μs | 24.119 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |  35.75 μs | 134.90 μs |  7.395 μs |  0.04 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 126.06 μs | 507.40 μs | 27.813 μs |  0.16 |    0.03 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 155.22 μs | 590.74 μs | 32.380 μs |  0.20 |    0.04 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 443.88 μs | 529.40 μs | 29.018 μs |  0.56 |    0.03 | 162.47 KB |       0.478 |
