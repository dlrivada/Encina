```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.67 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|---------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,134.69 μs | 639.11 μs | 35.03 μs |  1.00 |    0.00 | 340.23 KB |       1.000 |
| AddAsync                  |    68.29 μs | 321.57 μs | 17.63 μs |  0.06 |    0.01 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   228.22 μs | 642.90 μs | 35.24 μs |  0.20 |    0.03 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   201.04 μs | 556.11 μs | 30.48 μs |  0.18 |    0.02 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   655.42 μs | 692.72 μs | 37.97 μs |  0.58 |    0.03 | 162.16 KB |       0.477 |
