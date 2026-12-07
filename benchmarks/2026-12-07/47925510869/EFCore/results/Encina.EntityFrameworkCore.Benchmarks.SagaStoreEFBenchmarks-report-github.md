```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   147.77 μs | 392.12 μs | 21.493 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |    56.50 μs |  23.56 μs |  1.291 μs |  0.39 |    0.05 |    3.2 KB |        0.30 |
| UpdateAsync        |    79.89 μs |  97.20 μs |  5.328 μs |  0.55 |    0.07 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 1,280.66 μs |  43.81 μs |  2.401 μs |  8.78 |    1.02 | 328.38 KB |       31.20 |
