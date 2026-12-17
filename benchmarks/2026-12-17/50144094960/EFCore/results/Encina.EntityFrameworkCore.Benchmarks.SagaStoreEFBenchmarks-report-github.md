```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   160.12 μs | 169.09 μs |  9.268 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    62.96 μs |  42.70 μs |  2.340 μs |  0.39 |    0.02 |   3.18 KB |        0.30 |
| UpdateAsync        |    81.48 μs |  85.62 μs |  4.693 μs |  0.51 |    0.04 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,238.08 μs | 190.15 μs | 10.423 μs |  7.75 |    0.39 | 326.75 KB |       31.28 |
