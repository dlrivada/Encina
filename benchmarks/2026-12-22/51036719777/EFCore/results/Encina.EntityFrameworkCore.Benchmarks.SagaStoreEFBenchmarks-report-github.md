```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.63 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 146.11 μs | 645.91 μs | 35.405 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  41.46 μs | 161.38 μs |  8.846 μs |  0.30 |    0.09 |   3.18 KB |        0.30 |
| UpdateAsync        |  54.64 μs | 260.58 μs | 14.283 μs |  0.39 |    0.12 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 778.59 μs | 834.97 μs | 45.768 μs |  5.56 |    1.26 | 326.75 KB |       31.28 |
