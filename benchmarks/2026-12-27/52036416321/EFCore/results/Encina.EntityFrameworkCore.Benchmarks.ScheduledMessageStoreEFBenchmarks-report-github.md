```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.97 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                    | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 976.85 μs |  9.145 μs | 13.404 μs | 974.03 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |  74.40 μs |  2.520 μs |  3.614 μs |  73.08 μs |  0.08 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 198.61 μs |  9.206 μs | 13.778 μs | 191.41 μs |  0.20 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 192.70 μs |  6.378 μs |  8.940 μs | 190.40 μs |  0.20 |    0.01 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 581.46 μs | 11.984 μs | 17.937 μs | 581.57 μs |  0.60 |    0.02 | 162.04 KB |       0.476 |
