```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.02 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,325.58 μs | 672.09 μs | 36.839 μs |  1.00 |    0.00 | 340.35 KB |       1.000 |
| AddAsync                  |    61.52 μs |  54.52 μs |  2.989 μs |  0.05 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   194.88 μs | 314.97 μs | 17.264 μs |  0.15 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   214.68 μs | 861.21 μs | 47.206 μs |  0.16 |    0.03 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   734.94 μs | 605.69 μs | 33.200 μs |  0.55 |    0.03 | 162.16 KB |       0.476 |
