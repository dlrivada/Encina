```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|--------:|----------:|------------:|
| GetAsync           | 121.61 μs | 166.01 μs | 9.100 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |  51.47 μs | 166.36 μs | 9.119 μs |  0.42 |    0.07 |    3.2 KB |        0.30 |
| UpdateAsync        |  65.45 μs | 125.85 μs | 6.899 μs |  0.54 |    0.06 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 890.92 μs | 165.56 μs | 9.075 μs |  7.35 |    0.50 | 328.38 KB |       31.20 |
