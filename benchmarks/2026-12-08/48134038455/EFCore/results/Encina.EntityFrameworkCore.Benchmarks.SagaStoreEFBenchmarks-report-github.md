```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.58 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 212.68 μs | 171.79 μs |  9.417 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |  54.33 μs | 118.83 μs |  6.513 μs |  0.26 |    0.03 |    3.2 KB |        0.30 |
| UpdateAsync        |  58.13 μs |  63.51 μs |  3.481 μs |  0.27 |    0.02 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 897.01 μs | 268.97 μs | 14.743 μs |  4.22 |    0.17 | 328.38 KB |       31.20 |
