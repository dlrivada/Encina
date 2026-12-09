```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   141.48 μs |  72.33 μs |  3.964 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    58.10 μs |  49.16 μs |  2.694 μs |  0.41 |    0.02 |   3.18 KB |        0.30 |
| UpdateAsync        |    72.16 μs |  48.28 μs |  2.647 μs |  0.51 |    0.02 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,263.31 μs | 235.26 μs | 12.895 μs |  8.93 |    0.23 | 326.75 KB |       31.28 |
