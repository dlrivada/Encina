```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 134.95 μs | 208.32 μs | 11.419 μs |  1.00 |    0.00 |  10.57 KB |        1.00 |
| AddAsync           |  57.52 μs |  91.32 μs |  5.006 μs |  0.43 |    0.05 |   3.24 KB |        0.31 |
| UpdateAsync        |  76.61 μs | 114.79 μs |  6.292 μs |  0.57 |    0.06 |   5.62 KB |        0.53 |
| GetStuckSagasAsync | 975.40 μs | 473.00 μs | 25.927 μs |  7.26 |    0.56 | 333.18 KB |       31.52 |
