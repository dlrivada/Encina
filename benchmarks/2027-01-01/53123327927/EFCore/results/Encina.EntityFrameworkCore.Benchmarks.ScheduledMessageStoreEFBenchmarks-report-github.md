```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.58 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 949.23 μs |  74.23 μs |  4.069 μs |  1.00 |    0.00 | 340.38 KB |       1.000 |
| AddAsync                  |  46.35 μs |  42.33 μs |  2.320 μs |  0.05 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 139.65 μs | 144.38 μs |  7.914 μs |  0.15 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 165.19 μs | 556.47 μs | 30.502 μs |  0.17 |    0.03 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 551.14 μs | 161.53 μs |  8.854 μs |  0.58 |    0.01 | 162.04 KB |       0.476 |
