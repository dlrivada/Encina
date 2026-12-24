```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   145.44 μs | 194.29 μs | 10.650 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    60.13 μs |  97.20 μs |  5.328 μs |  0.41 |    0.04 |   3.18 KB |        0.30 |
| UpdateAsync        |    71.70 μs |  95.10 μs |  5.213 μs |  0.49 |    0.04 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,098.11 μs | 600.32 μs | 32.906 μs |  7.58 |    0.52 | 326.75 KB |       31.28 |
