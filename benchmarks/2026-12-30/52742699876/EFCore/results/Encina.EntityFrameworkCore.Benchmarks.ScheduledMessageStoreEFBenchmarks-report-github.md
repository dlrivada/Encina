```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.32GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 691.33 μs | 308.21 μs | 16.894 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |  34.46 μs | 135.83 μs |  7.445 μs |  0.05 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 114.98 μs | 327.42 μs | 17.947 μs |  0.17 |    0.02 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 109.37 μs | 334.33 μs | 18.326 μs |  0.16 |    0.02 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 401.94 μs | 456.26 μs | 25.009 μs |  0.58 |    0.03 | 162.04 KB |       0.476 |
