```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.65 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                    | Mean      | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|------:|----------:|------------:|
| GetDueMessagesAsync       | 964.92 μs |  5.677 μs |  8.142 μs |  1.00 | 340.23 KB |       1.000 |
| AddAsync                  |  44.77 μs |  1.447 μs |  2.121 μs |  0.05 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  | 139.92 μs | 10.126 μs | 14.195 μs |  0.15 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         | 132.17 μs |  2.907 μs |  4.076 μs |  0.14 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync | 554.89 μs |  7.464 μs | 10.705 μs |  0.58 | 162.04 KB |       0.476 |
