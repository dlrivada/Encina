```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.65 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   151.57 μs | 243.30 μs | 13.336 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    60.36 μs |  98.06 μs |  5.375 μs |  0.40 |    0.04 |   3.18 KB |        0.30 |
| UpdateAsync        |    96.27 μs | 309.52 μs | 16.966 μs |  0.64 |    0.11 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,251.48 μs | 325.72 μs | 17.854 μs |  8.30 |    0.67 | 326.75 KB |       31.28 |
