```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   220.61 μs | 488.00 μs | 26.749 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    79.91 μs |  41.53 μs |  2.277 μs |  0.37 |    0.04 |   3.18 KB |        0.30 |
| UpdateAsync        |   100.97 μs |  76.86 μs |  4.213 μs |  0.46 |    0.05 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,134.23 μs | 256.53 μs | 14.061 μs |  5.19 |    0.53 | 326.75 KB |       31.28 |
