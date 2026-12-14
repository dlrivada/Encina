```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 706.49 μs | 472.39 μs | 25.894 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |  34.29 μs | 124.12 μs |  6.804 μs |  0.05 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 113.78 μs | 153.47 μs |  8.412 μs |  0.16 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 110.69 μs | 311.57 μs | 17.078 μs |  0.16 |    0.02 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 407.53 μs | 564.86 μs | 30.962 μs |  0.58 |    0.04 | 162.27 KB |       0.477 |
