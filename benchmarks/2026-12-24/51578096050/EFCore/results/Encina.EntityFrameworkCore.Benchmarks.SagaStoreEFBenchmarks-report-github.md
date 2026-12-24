```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.41GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 112.26 μs | 166.36 μs |  9.119 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  31.62 μs | 139.97 μs |  7.672 μs |  0.28 |    0.06 |   3.18 KB |        0.30 |
| UpdateAsync        |  42.42 μs | 153.12 μs |  8.393 μs |  0.38 |    0.07 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 644.14 μs | 200.92 μs | 11.013 μs |  5.76 |    0.41 | 326.75 KB |       31.28 |
