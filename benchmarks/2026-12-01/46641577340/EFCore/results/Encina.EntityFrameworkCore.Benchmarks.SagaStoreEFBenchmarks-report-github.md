```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.47 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   154.99 μs | 107.93 μs |  5.916 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |    61.27 μs |  47.71 μs |  2.615 μs |  0.40 |    0.02 |    3.2 KB |        0.30 |
| UpdateAsync        |    79.33 μs | 102.44 μs |  5.615 μs |  0.51 |    0.04 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 1,174.08 μs | 676.00 μs | 37.054 μs |  7.58 |    0.32 | 328.38 KB |       31.20 |
