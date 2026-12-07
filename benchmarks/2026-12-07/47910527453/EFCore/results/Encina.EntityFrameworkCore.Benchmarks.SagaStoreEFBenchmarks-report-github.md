```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 183.88 μs | 159.34 μs |  8.734 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |  88.38 μs | 265.44 μs | 14.550 μs |  0.48 |    0.07 |    3.2 KB |        0.30 |
| UpdateAsync        |  91.35 μs | 107.31 μs |  5.882 μs |  0.50 |    0.03 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 921.95 μs | 188.15 μs | 10.313 μs |  5.02 |    0.21 | 328.38 KB |       31.20 |
