```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.45 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|--------:|----------:|------------:|
| GetAsync           | 119.79 μs |  91.91 μs | 5.038 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |  51.95 μs |  86.18 μs | 4.724 μs |  0.43 |    0.04 |    3.2 KB |        0.30 |
| UpdateAsync        |  58.72 μs |  65.25 μs | 3.577 μs |  0.49 |    0.03 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 883.36 μs | 156.24 μs | 8.564 μs |  7.38 |    0.28 | 328.49 KB |       31.22 |
