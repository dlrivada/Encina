```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.11GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 180.90 μs | 122.58 μs |  6.719 μs |  1.00 |    0.05 |  10.64 KB |        1.00 |
| AddAsync           |  77.97 μs |  29.20 μs |  1.601 μs |  0.43 |    0.02 |   3.27 KB |        0.31 |
| UpdateAsync        |  98.70 μs | 269.04 μs | 14.747 μs |  0.55 |    0.07 |   5.64 KB |        0.53 |
| GetStuckSagasAsync | 940.97 μs |  88.89 μs |  4.873 μs |  5.21 |    0.17 | 335.49 KB |       31.53 |
