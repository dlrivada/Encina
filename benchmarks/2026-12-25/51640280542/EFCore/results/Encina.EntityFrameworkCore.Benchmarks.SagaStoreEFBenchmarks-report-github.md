```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.44GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.65 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   252.83 μs | 352.37 μs | 19.315 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    76.15 μs | 106.59 μs |  5.843 μs |  0.30 |    0.03 |   3.18 KB |        0.30 |
| UpdateAsync        |   100.05 μs | 132.20 μs |  7.246 μs |  0.40 |    0.04 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,339.30 μs | 415.36 μs | 22.767 μs |  5.32 |    0.35 | 326.83 KB |       31.29 |
