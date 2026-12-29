```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 187.39 μs |  99.25 μs |  5.440 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  76.39 μs |  63.05 μs |  3.456 μs |  0.41 |    0.02 |   3.18 KB |        0.30 |
| UpdateAsync        |  86.88 μs |  14.26 μs |  0.782 μs |  0.46 |    0.01 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 905.15 μs | 215.98 μs | 11.838 μs |  4.83 |    0.13 | 326.75 KB |       31.28 |
