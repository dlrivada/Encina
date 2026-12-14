```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   136.11 μs | 132.93 μs |  7.286 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    54.34 μs |  36.03 μs |  1.975 μs |  0.40 |    0.02 |   3.18 KB |        0.30 |
| UpdateAsync        |    78.50 μs | 162.64 μs |  8.915 μs |  0.58 |    0.06 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,238.24 μs | 254.32 μs | 13.940 μs |  9.12 |    0.45 | 326.75 KB |       31.28 |
