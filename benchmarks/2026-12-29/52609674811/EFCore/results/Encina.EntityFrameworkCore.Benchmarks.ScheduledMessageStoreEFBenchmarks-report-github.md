```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.27 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 731.67 μs | 662.33 μs | 36.305 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |  37.40 μs | 147.72 μs |  8.097 μs |  0.05 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 114.84 μs | 321.51 μs | 17.623 μs |  0.16 |    0.02 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 109.54 μs | 337.62 μs | 18.506 μs |  0.15 |    0.02 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 430.04 μs | 651.43 μs | 35.707 μs |  0.59 |    0.05 | 162.04 KB |       0.476 |
