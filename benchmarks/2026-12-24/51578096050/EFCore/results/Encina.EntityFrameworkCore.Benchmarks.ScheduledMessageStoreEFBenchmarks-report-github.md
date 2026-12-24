```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.99 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|----------:|------------:|
| GetDueMessagesAsync       | 1,276.78 μs | 100.77 μs |  5.524 μs |  1.00 | 340.34 KB |       1.000 |
| AddAsync                  |    86.54 μs | 113.33 μs |  6.212 μs |  0.07 |   3.34 KB |       0.010 |
| RescheduleRecurringAsync  |   242.90 μs | 339.39 μs | 18.603 μs |  0.19 |  12.94 KB |       0.038 |
| MarkAsFailedAsync         |   269.26 μs | 349.69 μs | 19.168 μs |  0.21 |  12.84 KB |       0.038 |
| GetRecurringMessagesAsync |   797.82 μs | 190.92 μs | 10.465 μs |  0.62 | 162.45 KB |       0.477 |
