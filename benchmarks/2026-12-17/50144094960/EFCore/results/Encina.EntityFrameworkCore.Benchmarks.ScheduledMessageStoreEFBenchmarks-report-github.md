```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,270.20 μs | 360.99 μs | 19.787 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |    60.09 μs |  72.70 μs |  3.985 μs |  0.05 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   176.05 μs | 223.53 μs | 12.252 μs |  0.14 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   171.78 μs | 194.44 μs | 10.658 μs |  0.14 |    0.01 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   741.91 μs | 486.53 μs | 26.669 μs |  0.58 |    0.02 | 162.15 KB |       0.477 |
