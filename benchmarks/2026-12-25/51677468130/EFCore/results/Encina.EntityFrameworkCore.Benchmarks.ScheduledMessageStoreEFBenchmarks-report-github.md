```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.71 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetDueMessagesAsync       | 1,401.88 μs | 12.431 μs | 17.828 μs |  1.00 |    0.00 | 340.55 KB |       1.000 |
| AddAsync                  |    57.23 μs |  1.959 μs |  2.746 μs |  0.04 |    0.00 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   178.81 μs |  9.961 μs | 13.635 μs |  0.13 |    0.01 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   174.74 μs |  8.324 μs | 12.201 μs |  0.12 |    0.01 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   795.49 μs | 25.313 μs | 36.303 μs |  0.57 |    0.03 | 162.35 KB |       0.477 |
