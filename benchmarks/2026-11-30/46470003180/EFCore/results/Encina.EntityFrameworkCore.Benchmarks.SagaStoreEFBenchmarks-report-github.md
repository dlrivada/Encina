```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.51 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error       | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|------------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 117.57 μs |   405.00 μs | 22.200 μs |  1.00 |    0.00 |  10.64 KB |        1.00 |
| AddAsync           |  72.66 μs |   358.50 μs | 19.651 μs |  0.63 |    0.19 |   3.27 KB |        0.31 |
| UpdateAsync        |  45.46 μs |   131.93 μs |  7.231 μs |  0.40 |    0.09 |   5.64 KB |        0.53 |
| GetStuckSagasAsync | 884.83 μs | 1,019.62 μs | 55.889 μs |  7.73 |    1.48 | 335.63 KB |       31.54 |
