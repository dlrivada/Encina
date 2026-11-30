```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.51 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   150.60 μs | 356.34 μs | 19.532 μs |  1.00 |    0.00 |  10.64 KB |        1.00 |
| AddAsync           |    57.12 μs |  16.01 μs |  0.878 μs |  0.38 |    0.04 |   3.27 KB |        0.31 |
| UpdateAsync        |    80.63 μs | 161.43 μs |  8.849 μs |  0.54 |    0.08 |   5.64 KB |        0.53 |
| GetStuckSagasAsync | 1,350.42 μs | 304.26 μs | 16.677 μs |  9.06 |    0.96 | 335.49 KB |       31.53 |
