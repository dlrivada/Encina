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
| GetAsync           |   189.12 μs | 684.57 μs | 37.524 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    77.74 μs | 162.96 μs |  8.933 μs |  0.42 |    0.09 |   3.18 KB |        0.30 |
| UpdateAsync        |    94.60 μs | 517.42 μs | 28.361 μs |  0.51 |    0.16 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,286.93 μs | 589.35 μs | 32.304 μs |  6.99 |    1.25 | 326.75 KB |       31.28 |
