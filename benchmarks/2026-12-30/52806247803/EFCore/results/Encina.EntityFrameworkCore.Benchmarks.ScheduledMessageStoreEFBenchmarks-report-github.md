```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.03 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 958.33 μs | 128.09 μs |  7.021 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |  76.35 μs |  19.03 μs |  1.043 μs |  0.08 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 213.39 μs | 461.97 μs | 25.322 μs |  0.22 |    0.02 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 214.05 μs | 443.93 μs | 24.333 μs |  0.22 |    0.02 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 573.27 μs |  98.85 μs |  5.418 μs |  0.60 |    0.01 | 162.04 KB |       0.476 |
