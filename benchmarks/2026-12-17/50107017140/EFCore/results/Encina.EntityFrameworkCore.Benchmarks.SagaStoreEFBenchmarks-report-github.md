```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.95GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 108.93 μs | 389.97 μs | 21.376 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  40.53 μs | 179.67 μs |  9.848 μs |  0.38 |    0.11 |   3.18 KB |        0.30 |
| UpdateAsync        |  51.90 μs | 205.17 μs | 11.246 μs |  0.49 |    0.13 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 734.27 μs | 398.95 μs | 21.868 μs |  6.93 |    1.28 | 326.75 KB |       31.28 |
