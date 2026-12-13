```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.09 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           |  89.40 μs |  3.715 μs |  5.086 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  35.35 μs |  9.088 μs | 13.034 μs |  0.40 |    0.15 |   3.18 KB |        0.30 |
| UpdateAsync        |  34.30 μs |  3.510 μs |  4.920 μs |  0.38 |    0.06 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 662.14 μs | 11.383 μs | 16.324 μs |  7.43 |    0.44 | 326.75 KB |       31.28 |
