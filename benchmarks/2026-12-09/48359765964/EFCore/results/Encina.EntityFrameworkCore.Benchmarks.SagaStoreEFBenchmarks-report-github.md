```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.90GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   152.01 μs | 104.92 μs |  5.751 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    60.75 μs |  73.62 μs |  4.035 μs |  0.40 |    0.03 |   3.18 KB |        0.30 |
| UpdateAsync        |    75.69 μs |  58.98 μs |  3.233 μs |  0.50 |    0.02 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,116.94 μs | 210.41 μs | 11.533 μs |  7.36 |    0.25 | 326.75 KB |       31.28 |
