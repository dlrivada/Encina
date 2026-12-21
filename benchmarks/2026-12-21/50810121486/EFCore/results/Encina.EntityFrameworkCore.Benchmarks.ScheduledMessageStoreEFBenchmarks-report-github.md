```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.37 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 962.94 μs | 106.46 μs |  5.836 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |  75.79 μs |  26.44 μs |  1.449 μs |  0.08 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 211.35 μs | 271.05 μs | 14.857 μs |  0.22 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 226.64 μs | 312.30 μs | 17.118 μs |  0.24 |    0.02 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 621.24 μs | 167.97 μs |  9.207 μs |  0.65 |    0.01 | 162.04 KB |       0.476 |
