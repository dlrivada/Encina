```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   147.32 μs | 252.52 μs | 13.842 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    57.49 μs |  53.29 μs |  2.921 μs |  0.39 |    0.04 |   3.18 KB |        0.30 |
| UpdateAsync        |    76.39 μs |  96.65 μs |  5.298 μs |  0.52 |    0.05 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,445.65 μs | 623.96 μs | 34.201 μs |  9.87 |    0.86 | 327.05 KB |       31.31 |
