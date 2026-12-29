```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.37GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.99 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 975.93 μs | 183.65 μs | 10.066 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |  80.58 μs | 163.39 μs |  8.956 μs |  0.08 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 204.39 μs | 507.69 μs | 27.828 μs |  0.21 |    0.02 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 230.58 μs | 380.16 μs | 20.838 μs |  0.24 |    0.02 |  13.13 KB |       0.039 |
| GetRecurringMessagesAsync | 609.14 μs | 223.91 μs | 12.273 μs |  0.62 |    0.01 | 162.04 KB |       0.476 |
