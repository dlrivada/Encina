```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.54GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|--------:|----------:|------------:|
| GetAsync           |  97.34 μs | 420.49 μs | 23.05 μs |  1.00 |    0.00 |  10.55 KB |        1.00 |
| AddAsync           |  38.52 μs | 276.04 μs | 15.13 μs |  0.41 |    0.17 |   3.18 KB |        0.30 |
| UpdateAsync        |  53.03 μs | 225.02 μs | 12.33 μs |  0.57 |    0.17 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 632.31 μs | 345.76 μs | 18.95 μs |  6.77 |    1.54 | 326.75 KB |       30.96 |
