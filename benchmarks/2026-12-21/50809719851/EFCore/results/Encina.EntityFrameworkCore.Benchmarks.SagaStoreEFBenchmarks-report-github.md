```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |   150.01 μs | 100.17 μs |  5.491 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |    64.27 μs | 139.15 μs |  7.627 μs |  0.43 |    0.05 |   3.18 KB |        0.30 |
| UpdateAsync        |    86.92 μs | 264.32 μs | 14.488 μs |  0.58 |    0.09 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 1,286.02 μs | 172.47 μs |  9.454 μs |  8.58 |    0.28 | 326.75 KB |       31.28 |
