```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.44 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|---------:|------:|--------:|----------:|------------:|
| GetAsync           |   145.26 μs | 100.31 μs | 5.498 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |    55.23 μs |  20.86 μs | 1.143 μs |  0.38 |    0.01 |    3.2 KB |        0.30 |
| UpdateAsync        |    73.23 μs |  58.57 μs | 3.210 μs |  0.50 |    0.03 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 1,240.35 μs | 151.92 μs | 8.327 μs |  8.55 |    0.28 | 328.38 KB |       31.20 |
