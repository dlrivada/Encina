```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|--------:|----------:|------------:|
| GetAsync           | 124.31 μs | 147.46 μs | 8.083 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  47.25 μs |  51.22 μs | 2.808 μs |  0.38 |    0.03 |   3.18 KB |        0.30 |
| UpdateAsync        |  59.16 μs |  38.44 μs | 2.107 μs |  0.48 |    0.03 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 888.70 μs | 135.12 μs | 7.406 μs |  7.17 |    0.42 | 326.75 KB |       31.28 |
