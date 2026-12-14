```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.08GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error       | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|------------:|---------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,025.93 μs | 1,228.14 μs | 67.32 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |    77.43 μs |   595.59 μs | 32.65 μs |  0.08 |    0.03 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   274.79 μs |   921.72 μs | 50.52 μs |  0.27 |    0.05 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   222.62 μs |   479.16 μs | 26.26 μs |  0.22 |    0.03 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   554.58 μs | 1,034.83 μs | 56.72 μs |  0.54 |    0.06 | 162.04 KB |       0.476 |
